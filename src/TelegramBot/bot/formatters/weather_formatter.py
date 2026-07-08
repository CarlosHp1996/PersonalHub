# bot/formatters/weather_formatter.py
from bot.formatters.bill_formatter import escape_markdown


def format_weather(data: dict) -> str:
    """Formats the response from GET /api/weather/current into a Telegram message."""
    data = data or {}
    city = escape_markdown(data.get("city", "—"))
    temp = escape_markdown(f"{data.get('temperatureC', 0):.0f}")
    condition = escape_markdown(data.get("condition", "Desconhecido"))
    humidity = data.get("humidity", 0)
    wind = escape_markdown(f"{data.get('windSpeedKmh', 0):.0f}")

    return (
        f"🌤️ *Clima — {city}*\n"
        f"🌡️ Temperatura: {temp}°C\n"
        f"☁️ Condição: {condition}\n"
        f"💧 Umidade: {humidity}%\n"
        f"💨 Vento: {wind} km/h"
    )
