# bot/formatters/polymarket_formatter.py
from bot.formatters.bill_formatter import escape_markdown


def _unavailable(section: str) -> bool:
    """
    True when the .NET API returned its graceful-degradation placeholder (no
    Polymarket credentials configured yet, or the tracker hasn't produced data
    yet). AssistantAPI signals this by omitting `updatedAt`/`lastTradeAt`.
    """
    return not section or not section.get("updatedAt")


def format_portfolio(data: dict) -> str:
    """Formats GET /api/polymarket/portfolio (also used by /polymarket)."""
    if _unavailable(data):
        return "🎯 *Polymarket*\n_Indisponível — tracker não configurado ou sem dados ainda_"

    total = escape_markdown(f"{data.get('totalValueUsd', 0):,.2f}")
    positions = data.get("openPositions", 0)
    upnl = data.get("unrealizedPnlUsd", 0)
    upnl_pct = data.get("unrealizedPnlPct", 0)
    rpnl = escape_markdown(f"{data.get('realizedPnlUsd', 0):+.2f}")
    emoji = "🟢" if upnl >= 0 else "🔴"
    upnl_str = escape_markdown(f"{upnl:+.2f} ({upnl_pct:+.2f}%)")
    wss = "🟢 conectado" if data.get("wssConnected") else "🔴 desconectado"

    return "\n".join([
        "🎯 *Polymarket*",
        f"Valor total: $ {total}",
        f"Posições abertas: {positions}",
        f"{emoji} PnL não realizado: $ {upnl_str}",
        f"PnL realizado: $ {rpnl}",
        f"WebSocket: {wss}",
    ])


def format_pnl(data: dict) -> str:
    """Formats a PnL-focused view for /pnl."""
    if _unavailable(data):
        return "💰 *PnL Polymarket*\n_Indisponível_"

    upnl = data.get("unrealizedPnlUsd", 0)
    upnl_pct = data.get("unrealizedPnlPct", 0)
    rpnl = data.get("realizedPnlUsd", 0)
    total = upnl + rpnl

    return "\n".join([
        "💰 *PnL Polymarket*",
        f"Não realizado: $ {escape_markdown(f'{upnl:+.2f} ({upnl_pct:+.2f}%)')}",
        f"Realizado: $ {escape_markdown(f'{rpnl:+.2f}')}",
        f"Total: $ {escape_markdown(f'{total:+.2f}')}",
    ])


def format_positions(positions: list) -> str:
    """Formats GET /api/polymarket/positions for /positions."""
    if not positions:
        return "📈 *Posições Polymarket*\n_Indisponível — nenhuma posição aberta ou tracker não configurado_"

    lines = ["📈 *Posições Abertas*"]
    for p in positions:
        question = escape_markdown((p.get("marketQuestion") or "")[:60])
        outcome = escape_markdown(p.get("outcome", ""))
        pnl = p.get("unrealizedPnlUsd", 0)
        pnl_pct = p.get("unrealizedPnlPct", 0)
        emoji = "🟢" if pnl >= 0 else "🔴"
        pnl_str = escape_markdown(f"{pnl:+.2f} ({pnl_pct:+.2f}%)")
        lines.append(f"{emoji} {question} \\({outcome}\\): $ {pnl_str}")
    return "\n".join(lines)


def format_trades(trades: list) -> str:
    """Formats GET /api/polymarket/trades for /trades (last 10)."""
    if not trades:
        return "📜 *Últimas Negociações*\n_Indisponível_"

    lines = ["📜 *Últimas Negociações*"]
    for t in trades[:10]:
        side = escape_markdown(t.get("side", ""))
        size = escape_markdown(f"{t.get('size', 0):.2f}")
        price = escape_markdown(f"{t.get('price', 0):.3f}")
        outcome = escape_markdown(t.get("outcome", ""))
        lines.append(f"• {side} {size} @ {price} \\({outcome}\\)")
    return "\n".join(lines)
