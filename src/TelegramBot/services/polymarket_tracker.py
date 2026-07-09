# services/polymarket_tracker.py
import asyncio
import json
import logging
from datetime import datetime, timezone

import httpx

from config import settings

logger = logging.getLogger(__name__)

_REQUIRED_CREDENTIALS = (
    "POLYMARKET_API_KEY",
    "POLYMARKET_API_SECRET",
    "POLYMARKET_API_PASSPHRASE",
    "POLYMARKET_WALLET_ADDRESS",
)

PORTFOLIO_CACHE_KEY = "polymarket:portfolio"
POSITIONS_CACHE_KEY = "polymarket:positions"
WSS_STATUS_KEY = "polymarket:wss:status"
CACHE_TTL_SECONDS = 300


def is_configured() -> bool:
    """
    True only when every Polymarket credential is set. This is the single
    graceful-degradation switch: without credentials the tracker never starts,
    the cache stays empty, and the .NET API/bot commands report "indisponível"
    instead of crashing or showing misleading zeros.
    """
    return all(getattr(settings, key) for key in _REQUIRED_CREDENTIALS)


def build_portfolio_summary(positions: list[dict], value: dict, wss_connected: bool = False) -> dict:
    """
    Shapes a portfolio summary matching AssistantAPI's PolymarketPortfolioResponse
    (camelCase keys — read by .NET's case-insensitive System.Text.Json Web defaults).
    Defensive against missing/partial fields since the exact Polymarket response
    shape can only be confirmed against the live API once credentials exist.
    """
    positions = positions or []
    open_positions = [p for p in positions if not p.get("redeemable")]

    unrealized = sum(float(p.get("cashPnl") or 0) for p in positions)
    realized = sum(float(p.get("realizedPnl") or 0) for p in positions)
    cost_basis = sum(float(p.get("size") or 0) * float(p.get("avgPrice") or 0) for p in positions)

    total_value = (value or {}).get("value")
    if total_value is None:
        total_value = sum(
            float(p.get("size") or 0) * float(p.get("curPrice") or p.get("avgPrice") or 0)
            for p in positions
        )

    unrealized_pct = round(unrealized / cost_basis * 100, 2) if cost_basis else 0.0

    trade_times = [p["lastTradeTime"] for p in positions if p.get("lastTradeTime")]
    last_trade_at = max(trade_times) if trade_times else None

    return {
        "totalValueUsd": round(float(total_value or 0), 2),
        "openPositions": len(open_positions),
        "unrealizedPnlUsd": round(unrealized, 2),
        "unrealizedPnlPct": unrealized_pct,
        "realizedPnlUsd": round(realized, 2),
        "lastTradeAt": last_trade_at,
        "wssConnected": wss_connected,
        "updatedAt": datetime.now(timezone.utc).isoformat(),
    }


def build_position_cache_entry(position: dict) -> dict:
    """Shapes one position matching AssistantAPI's PolymarketPositionResponse."""
    size = float(position.get("size") or 0)
    avg_price = float(position.get("avgPrice") or 0)
    current_price = position.get("curPrice")
    current_price = float(current_price) if current_price is not None else avg_price

    cost_basis = size * avg_price
    current_value = size * current_price
    pnl = current_value - cost_basis
    pnl_pct = round(pnl / cost_basis * 100, 2) if cost_basis else 0.0

    return {
        "marketId": position.get("market") or position.get("conditionId") or "",
        "marketQuestion": position.get("title", ""),
        "outcome": position.get("outcome", ""),
        "size": size,
        "avgPrice": avg_price,
        "currentPrice": current_price,
        "costBasisUsd": round(cost_basis, 2),
        "currentValueUsd": round(current_value, 2),
        "unrealizedPnlUsd": round(pnl, 2),
        "unrealizedPnlPct": pnl_pct,
    }


class PolymarketTracker:
    """
    REST polling (every 60s) + WebSocket User Channel listener, per
    ARCHITECTURE.md §10. `redis_client` and `db_pool` are injected so tests can
    supply fakes; `db_pool` may be None (persistence is best-effort — cache
    keeps working even if Postgres is unreachable).
    """

    def __init__(self, redis_client, db_pool=None):
        self.redis = redis_client
        self.db_pool = db_pool
        self._reconnect_delay = 5
        self._wss_connected = False

    async def start(self):
        if not is_configured():
            logger.warning(
                "Polymarket credentials not configured — tracker disabled, "
                "commands will report 'indisponível'."
            )
            return
        await asyncio.gather(self._wss_listener(), self._rest_poller())

    # ---- WebSocket ---------------------------------------------------------

    async def _wss_listener(self):
        import websockets  # imported lazily so tests don't require a live socket

        while True:
            try:
                async with websockets.connect(settings.POLYMARKET_WSS_URL) as ws:
                    await self._authenticate(ws)
                    self._wss_connected = True
                    await self._set_wss_status("connected")
                    self._reconnect_delay = 5

                    heartbeat_task = asyncio.create_task(self._heartbeat(ws))
                    try:
                        async for raw in ws:
                            if raw == "{}":
                                continue
                            await self.handle_event(json.loads(raw))
                    finally:
                        heartbeat_task.cancel()
            except Exception as e:
                self._wss_connected = False
                logger.error("Polymarket WSS error: %s. Reconnecting in %ss", e, self._reconnect_delay)
                await self._set_wss_status("disconnected")
                await asyncio.sleep(self._reconnect_delay)
                self._reconnect_delay = min(self._reconnect_delay * 2, 60)

    async def _authenticate(self, ws):
        auth = {
            "auth": {
                "apiKey": settings.POLYMARKET_API_KEY,
                "secret": settings.POLYMARKET_API_SECRET,
                "passphrase": settings.POLYMARKET_API_PASSPHRASE,
            },
            "type": "user",
        }
        await ws.send(json.dumps(auth))

    async def _heartbeat(self, ws):
        while True:
            await asyncio.sleep(10)
            await ws.send("{}")

    async def _set_wss_status(self, status: str):
        try:
            await self.redis.set(WSS_STATUS_KEY, status, ex=60)
        except Exception as e:
            logger.warning("Could not update Polymarket WSS status in cache: %s", e)

    # ---- Event handling -----------------------------------------------------

    async def handle_event(self, event: dict):
        event_type = event.get("event_type")
        if event_type == "order":
            await self._upsert_order(event)
        elif event_type == "trade":
            await self._insert_trade(event)
            await self.snapshot_portfolio()

    # ---- REST polling ---------------------------------------------------------

    async def _rest_poller(self):
        while True:
            await self.snapshot_portfolio()
            await asyncio.sleep(60)

    async def snapshot_portfolio(self) -> dict:
        """Fetches positions + value from the CLOB REST API, persists and caches them."""
        try:
            async with httpx.AsyncClient(timeout=15.0) as client:
                positions_resp = await client.get(
                    f"{settings.POLYMARKET_CLOB_API_URL}/positions",
                    params={"user": settings.POLYMARKET_WALLET_ADDRESS, "sizeThreshold": "0.1"},
                )
                positions_resp.raise_for_status()
                value_resp = await client.get(
                    f"{settings.POLYMARKET_CLOB_API_URL}/value-of-positions",
                    params={"user": settings.POLYMARKET_WALLET_ADDRESS},
                )
                value_resp.raise_for_status()

            positions = positions_resp.json()
            value = value_resp.json()

            await self._snapshot_positions_to_db(positions)
            summary = await self._cache_portfolio(positions, value)
            return summary
        except Exception as e:
            logger.error("Polymarket REST poll failed: %s", e)
            return {}

    async def _cache_portfolio(self, positions: list, value: dict) -> dict:
        summary = build_portfolio_summary(positions, value, wss_connected=self._wss_connected)
        await self.redis.set(PORTFOLIO_CACHE_KEY, json.dumps(summary), ex=CACHE_TTL_SECONDS)

        cached_positions = [build_position_cache_entry(p) for p in (positions or [])]
        await self.redis.set(POSITIONS_CACHE_KEY, json.dumps(cached_positions), ex=CACHE_TTL_SECONDS)
        return summary

    async def get_portfolio_summary(self) -> dict:
        """Used by the /polymarket command path when bypassing the .NET API is desired."""
        cached = await self.redis.get(PORTFOLIO_CACHE_KEY)
        if cached:
            return json.loads(cached)
        return await self.snapshot_portfolio()

    # ---- Postgres persistence (best-effort) ---------------------------------

    async def _snapshot_positions_to_db(self, positions: list):
        if not self.db_pool:
            return
        try:
            async with self.db_pool.acquire() as conn:
                for p in positions or []:
                    await conn.execute(
                        """
                        INSERT INTO polymarket_positions
                            (id, market_id, market_question, asset_id, outcome, size, avg_price,
                             current_price, unrealized_pnl, status, snapshotted_at)
                        VALUES (gen_random_uuid(), $1, $2, $3, $4, $5, $6, $7, $8, 'open', now())
                        """,
                        p.get("market") or p.get("conditionId") or "",
                        p.get("title", ""),
                        p.get("asset", ""),
                        p.get("outcome", ""),
                        float(p.get("size") or 0),
                        float(p.get("avgPrice") or 0),
                        float(p["curPrice"]) if p.get("curPrice") is not None else None,
                        float(p["cashPnl"]) if p.get("cashPnl") is not None else None,
                    )
        except Exception as e:
            logger.error("Failed to persist Polymarket positions: %s", e)

    async def _upsert_order(self, event: dict):
        if not self.db_pool:
            return
        try:
            async with self.db_pool.acquire() as conn:
                await conn.execute(
                    """
                    INSERT INTO polymarket_orders
                        (id, order_id, market_id, asset_id, side, outcome, original_size,
                         size_matched, price, order_type, status, expiration, created_at, updated_at)
                    VALUES (gen_random_uuid(), $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, now(), now())
                    ON CONFLICT (order_id) DO UPDATE SET
                        size_matched = EXCLUDED.size_matched,
                        status = EXCLUDED.status,
                        updated_at = now()
                    """,
                    event.get("id", ""),
                    event.get("market", ""),
                    event.get("asset_id", ""),
                    event.get("side", ""),
                    event.get("outcome", ""),
                    float(event.get("original_size") or 0),
                    float(event.get("size_matched") or 0),
                    float(event.get("price") or 0),
                    event.get("order_type"),
                    event.get("status", ""),
                    None,
                )
        except Exception as e:
            logger.error("Failed to upsert Polymarket order: %s", e)

    async def _insert_trade(self, event: dict):
        if not self.db_pool:
            return
        try:
            async with self.db_pool.acquire() as conn:
                await conn.execute(
                    """
                    INSERT INTO polymarket_trades
                        (id, trade_id, market_id, asset_id, side, size, price, fee_rate_bps,
                         outcome, status, trader_side, transaction_hash, matched_at, created_at)
                    VALUES (gen_random_uuid(), $1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, now(), now())
                    ON CONFLICT (trade_id) DO NOTHING
                    """,
                    event.get("id", ""),
                    event.get("market", ""),
                    event.get("asset_id", ""),
                    event.get("side", ""),
                    float(event.get("size") or 0),
                    float(event.get("price") or 0),
                    int(event.get("fee_rate_bps") or 0),
                    event.get("outcome", ""),
                    event.get("status", ""),
                    event.get("trader_side"),
                    event.get("transaction_hash"),
                )
        except Exception as e:
            logger.error("Failed to insert Polymarket trade: %s", e)
