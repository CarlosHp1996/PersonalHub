from bot.formatters.polymarket_formatter import (
    format_pnl,
    format_portfolio,
    format_positions,
    format_trades,
)

PORTFOLIO = {
    "totalValueUsd": 1245.50,
    "openPositions": 4,
    "unrealizedPnlUsd": 87.30,
    "unrealizedPnlPct": 7.54,
    "realizedPnlUsd": 320.00,
    "lastTradeAt": "2026-07-01T18:44:00Z",
    "wssConnected": True,
    "updatedAt": "2026-07-08T06:58:00Z",
}

POSITIONS = [{
    "marketId": "0xabc", "marketQuestion": "Will BTC exceed $100k by April 2026?",
    "outcome": "YES", "size": 50.0, "avgPrice": 0.57, "currentPrice": 0.72,
    "costBasisUsd": 28.50, "currentValueUsd": 36.00,
    "unrealizedPnlUsd": 7.50, "unrealizedPnlPct": 26.32,
}]

TRADES = [{"side": "BUY", "size": 50.0, "price": 0.57, "outcome": "YES"}]


def test_format_portfolio_shows_data_when_available():
    result = format_portfolio(PORTFOLIO)
    assert "Polymarket" in result
    assert "1.245,50" not in result  # uses plain :,.2f (dot thousands), not BR format
    assert "conectado" in result
    assert "Indisponível" not in result


def test_format_portfolio_shows_unavailable_when_not_configured():
    # AssistantAPI's empty-portfolio response: zeroed fields, no updatedAt
    empty = {"totalValueUsd": 0, "openPositions": 0, "unrealizedPnlUsd": 0,
             "unrealizedPnlPct": 0, "realizedPnlUsd": 0, "lastTradeAt": None,
             "wssConnected": False, "updatedAt": None}
    result = format_portfolio(empty)
    assert "Indisponível" in result


def test_format_portfolio_handles_none():
    assert "Indisponível" in format_portfolio(None)


def test_format_pnl_shows_unavailable_when_missing():
    assert "Indisponível" in format_pnl({})


def test_format_pnl_shows_totals_when_available():
    result = format_pnl(PORTFOLIO)
    assert "Não realizado" in result
    assert "Realizado" in result


def test_format_positions_lists_each_position():
    result = format_positions(POSITIONS)
    assert "YES" in result
    assert "Posições Abertas" in result


def test_format_positions_shows_unavailable_when_empty():
    assert "Indisponível" in format_positions([])


def test_format_trades_lists_recent_trades():
    result = format_trades(TRADES)
    assert "BUY" in result


def test_format_trades_shows_unavailable_when_empty():
    assert "Indisponível" in format_trades([])
