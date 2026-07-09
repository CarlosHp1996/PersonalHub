import json
from unittest.mock import AsyncMock, patch
import services.polymarket_tracker as pt
from services.polymarket_tracker import (
    PolymarketTracker,
    is_configured,
    build_portfolio_summary,
    build_position_cache_entry,
)

POSITIONS = [
    {
        "market": "0xabc", "title": "Will BTC exceed $100k?", "asset": "asset-1",
        "outcome": "YES", "size": 50.0, "avgPrice": 0.57, "curPrice": 0.72,
        "cashPnl": 7.5, "realizedPnl": 0.0, "redeemable": False,
        "lastTradeTime": "2026-07-01T18:44:00Z",
    }
]
VALUE = {"value": 36.0}


def test_is_configured_false_when_missing_credentials(monkeypatch):
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_KEY", "")
    assert is_configured() is False


def test_is_configured_true_when_all_credentials_present(monkeypatch):
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_KEY", "k")
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_SECRET", "s")
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_PASSPHRASE", "p")
    monkeypatch.setattr(pt.settings, "POLYMARKET_WALLET_ADDRESS", "0xwallet")
    assert is_configured() is True


def test_build_portfolio_summary_computes_pnl_and_value():
    summary = build_portfolio_summary(POSITIONS, VALUE, wss_connected=True)
    assert summary["totalValueUsd"] == 36.0
    assert summary["openPositions"] == 1
    assert summary["unrealizedPnlUsd"] == 7.5
    assert summary["wssConnected"] is True
    assert summary["updatedAt"] is not None


def test_build_portfolio_summary_handles_empty_positions():
    summary = build_portfolio_summary([], {}, wss_connected=False)
    assert summary["totalValueUsd"] == 0
    assert summary["openPositions"] == 0
    assert summary["unrealizedPnlPct"] == 0.0


def test_build_position_cache_entry_shapes_fields():
    entry = build_position_cache_entry(POSITIONS[0])
    assert entry["marketId"] == "0xabc"
    assert entry["costBasisUsd"] == 28.5
    assert entry["currentValueUsd"] == 36.0
    assert entry["unrealizedPnlUsd"] == 7.5


async def test_handle_event_should_call_upsert_order_when_event_type_is_order():
    tracker = PolymarketTracker(redis_client=AsyncMock())
    tracker._upsert_order = AsyncMock()
    tracker._insert_trade = AsyncMock()
    tracker.snapshot_portfolio = AsyncMock()

    await tracker.handle_event({"event_type": "order", "id": "o1"})

    tracker._upsert_order.assert_awaited_once()
    tracker._insert_trade.assert_not_called()
    tracker.snapshot_portfolio.assert_not_called()


async def test_handle_event_should_call_insert_trade_when_event_type_is_trade():
    tracker = PolymarketTracker(redis_client=AsyncMock())
    tracker._upsert_order = AsyncMock()
    tracker._insert_trade = AsyncMock()
    tracker.snapshot_portfolio = AsyncMock()

    await tracker.handle_event({"event_type": "trade", "id": "t1"})

    tracker._insert_trade.assert_awaited_once()


async def test_handle_event_should_call_refresh_positions_after_trade():
    tracker = PolymarketTracker(redis_client=AsyncMock())
    tracker._insert_trade = AsyncMock()
    tracker.snapshot_portfolio = AsyncMock()

    await tracker.handle_event({"event_type": "trade", "id": "t1"})

    tracker.snapshot_portfolio.assert_awaited_once()


async def test_get_portfolio_summary_should_return_cached_when_cache_hit():
    redis_mock = AsyncMock()
    redis_mock.get.return_value = json.dumps({"totalValueUsd": 100.0})
    tracker = PolymarketTracker(redis_client=redis_mock)
    tracker.snapshot_portfolio = AsyncMock()

    result = await tracker.get_portfolio_summary()

    assert result["totalValueUsd"] == 100.0
    tracker.snapshot_portfolio.assert_not_called()


async def test_get_portfolio_summary_should_call_rest_poller_when_cache_miss():
    redis_mock = AsyncMock()
    redis_mock.get.return_value = None
    tracker = PolymarketTracker(redis_client=redis_mock)
    tracker.snapshot_portfolio = AsyncMock(return_value={"totalValueUsd": 0.0})

    result = await tracker.get_portfolio_summary()

    tracker.snapshot_portfolio.assert_awaited_once()
    assert result == {"totalValueUsd": 0.0}


async def test_authenticate_should_send_correct_auth_message(monkeypatch):
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_KEY", "key-1")
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_SECRET", "secret-1")
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_PASSPHRASE", "pass-1")

    tracker = PolymarketTracker(redis_client=AsyncMock())
    ws = AsyncMock()

    await tracker._authenticate(ws)

    sent = json.loads(ws.send.await_args.args[0])
    assert sent["auth"]["apiKey"] == "key-1"
    assert sent["auth"]["secret"] == "secret-1"
    assert sent["auth"]["passphrase"] == "pass-1"
    assert sent["type"] == "user"


async def test_start_is_noop_when_not_configured(monkeypatch):
    monkeypatch.setattr(pt.settings, "POLYMARKET_API_KEY", "")
    tracker = PolymarketTracker(redis_client=AsyncMock())
    tracker._wss_listener = AsyncMock()
    tracker._rest_poller = AsyncMock()

    await tracker.start()

    tracker._wss_listener.assert_not_called()
    tracker._rest_poller.assert_not_called()
