from bot.formatters.report_formatter import build_report

MARKET = {
    "crypto": {"btc": {"price": 570000.0, "changePct24h": 2.4}},
    "fx": {"usdBrl": {"price": 5.70, "changePct24h": -0.3}},
    "metals": {"goldBrlOz": {"price": 18000.0, "changePct24h": 0.8}},
}
BILLS = {"data": [], "summary": {"totalPending": 2, "totalOverdue": 1, "totalAmountDue": 250.40}}
WEATHER = {"city": "Londrina", "temperatureC": 27, "condition": "Céu limpo", "humidity": 58, "windSpeedKmh": 11}
NEWS = [{"title": "Mercado sobe", "source": "InfoMoney"}, {"title": "Dólar recua", "source": "Valor"}]
POLYMARKET = {
    "totalValueUsd": 1245.50, "openPositions": 4, "unrealizedPnlUsd": 87.30,
    "unrealizedPnlPct": 7.54, "realizedPnlUsd": 320.00, "lastTradeAt": "2026-07-01T18:44:00Z",
    "wssConnected": True, "updatedAt": "2026-07-08T06:58:00Z",
}


def test_build_report_includes_all_sections_when_all_data_provided():
    result = build_report(MARKET, BILLS, WEATHER, NEWS, POLYMARKET)
    assert "Bom dia" in result
    assert "Mercados" in result
    assert "Contas" in result
    assert "Londrina" in result          # weather
    assert "Polymarket" in result
    assert "Notícias" in result
    assert "InfoMoney" in result         # news source
    assert "250,40" in result            # bills total, BR format
    assert "Indisponível" not in result


def test_build_report_shows_unavailable_when_market_missing():
    result = build_report(Exception("market down"), BILLS, WEATHER, NEWS, POLYMARKET)
    assert "📊 *Mercados*\n_Indisponível_" in result
    # other sections still render
    assert "Londrina" in result
    assert "Notícias" in result


def test_build_report_handles_all_sections_failing():
    result = build_report(None, Exception("x"), None, Exception("y"), None)
    assert result.count("_Indisponível_") == 5


def test_build_report_handles_empty_news():
    result = build_report(MARKET, BILLS, WEATHER, [], POLYMARKET)
    assert "📰 *Notícias*\n_Indisponível_" in result


def test_build_report_shows_unavailable_when_polymarket_not_configured():
    # AssistantAPI's graceful-degradation shape: no updatedAt when unconfigured.
    unconfigured = {"totalValueUsd": 0, "openPositions": 0, "updatedAt": None}
    result = build_report(MARKET, BILLS, WEATHER, NEWS, unconfigured)
    assert "🎯 *Polymarket*" in result
    assert "Indisponível" in result
