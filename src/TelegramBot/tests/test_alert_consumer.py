import json

from consumers.alert_consumer import parse_alert_message


def test_parse_alert_message_masstransit_envelope():
    body = json.dumps({
        "messageId": "abc",
        "messageType": ["urn:message:AssistantAPI...:AlertTriggeredMessage"],
        "message": {"alertId": "id-1", "message": "Reunião às 9h", "triggeredAt": "2026-07-09T09:00:00Z"},
    }).encode()

    result = parse_alert_message(body)

    assert result["alert_id"] == "id-1"
    assert result["text"] == "Reunião às 9h"


def test_parse_alert_message_flat_payload():
    body = json.dumps({"alertId": "id-2", "message": "Pagar conta"}).encode()

    result = parse_alert_message(body)

    assert result["alert_id"] == "id-2"
    assert result["text"] == "Pagar conta"
