from datetime import datetime

from bot.handlers.reminder_handler import parse_reminder


def test_parse_reminder_extracts_date_and_message():
    trigger, message = parse_reminder("amanhã 9h reunião com o time")
    assert isinstance(trigger, datetime)
    assert "reunião" in message.lower()
    assert "amanhã" not in message.lower()   # date portion stripped from message


def test_parse_reminder_handles_weekday():
    trigger, message = parse_reminder("sexta-feira 20h jantar em família")
    assert isinstance(trigger, datetime)
    assert "jantar" in message.lower()


def test_parse_reminder_returns_none_for_garbage():
    trigger, message = parse_reminder("zzzz sem data alguma zzzz")
    assert trigger is None
    assert message == "zzzz sem data alguma zzzz"
