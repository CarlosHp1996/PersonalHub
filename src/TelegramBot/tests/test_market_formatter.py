import pytest
from bot.formatters.market_formatter import format_market, format_crypto, format_fx
from bot.formatters.weather_formatter import format_weather


def test_format_market_full():
    data = {
        "crypto": {
            "btc": {"price": 570000.0, "changePct24h": 2.4},
            "eth": {"price": 17100.0, "changePct24h": -0.8},
            "sol": {"price": 855.0, "changePct24h": 5.0},
        },
        "fx": {
            "usdBrl": {"price": 5.70, "changePct24h": -0.3},
            "eurBrl": {"price": 6.20, "changePct24h": 0.1},
        },
        "metals": {"goldBrlOz": {"price": 18000.0, "changePct24h": 0.8}},
        "lastUpdated": "2026-07-08T12:00:00Z",
    }
    result = format_market(data)

    assert "Bitcoin" in result
    assert "570\\.000,00" in result  # BRL formatting, MarkdownV2-escaped dot
    assert "🔼" in result            # up arrow for positive change
    assert "🔽" in result            # down arrow for negative change
    assert "Dólar" in result
    assert "Ouro" in result


def test_format_market_handles_missing_quotes():
    data = {"crypto": {"btc": None}, "fx": {}, "metals": {}}
    result = format_market(data)
    assert "indisponível" in result


def test_format_crypto_only():
    data = {"btc": {"price": 500000.0, "changePct24h": 0.0}}
    result = format_crypto(data)
    assert "Cripto" in result
    assert "➡️" in result   # flat arrow for zero change


def test_format_fx_only():
    data = {"usdBrl": {"price": 5.74, "changePct24h": -0.3}}
    result = format_fx(data)
    assert "Câmbio" in result
    assert "Dólar" in result


def test_format_weather():
    data = {
        "city": "Londrina",
        "temperatureC": 27.6,
        "condition": "Céu limpo",
        "humidity": 58,
        "windSpeedKmh": 11.4,
    }
    result = format_weather(data)
    assert "Londrina" in result
    assert "28°C" in result   # rounded
    assert "58%" in result
    assert "km/h" in result
