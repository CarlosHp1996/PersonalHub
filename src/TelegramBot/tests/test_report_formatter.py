from bot.formatters.report_formatter import build_report

MARKET = {
    "crypto": {"btc": {"price": 570000.0, "changePct24h": 2.4}},
    "fx": {"usdBrl": {"price": 5.70, "changePct24h": -0.3}},
    "metals": {"goldBrlOz": {"price": 18000.0, "changePct24h": 0.8}},
}
BILLS = {"data": [], "summary": {"totalPending": 2, "totalOverdue": 1, "totalAmountDue": 250.40}}
WEATHER = {"city": "Londrina", "temperatureC": 27, "condition": "Céu limpo", "humidity": 58, "windSpeedKmh": 11}
NEWS = [{"title": "Mercado sobe", "source": "InfoMoney"}, {"title": "Dólar recua", "source": "Valor"}]


def test_build_report_includes_all_sections_when_all_data_provided():
    result = build_report(MARKET, BILLS, WEATHER, NEWS)
    assert "Bom dia" in result
    assert "Mercados" in result
    assert "Contas" in result
    assert "Londrina" in result          # weather
    assert "Notícias" in result
    assert "InfoMoney" in result         # news source
    assert "250,40" in result            # bills total, BR format
    assert "Indisponível" not in result


def test_build_report_shows_unavailable_when_market_missing():
    result = build_report(Exception("market down"), BILLS, WEATHER, NEWS)
    assert "📊 *Mercados*\n_Indisponível_" in result
    # other sections still render
    assert "Londrina" in result
    assert "Notícias" in result


def test_build_report_handles_all_sections_failing():
    result = build_report(None, Exception("x"), None, Exception("y"))
    assert result.count("_Indisponível_") == 4


def test_build_report_handles_empty_news():
    result = build_report(MARKET, BILLS, WEATHER, [])
    assert "📰 *Notícias*\n_Indisponível_" in result
