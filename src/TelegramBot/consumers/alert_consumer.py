# consumers/alert_consumer.py
import asyncio
import json
import logging

import aio_pika

from bot.formatters.bill_formatter import escape_markdown
from config import settings

logger = logging.getLogger(__name__)

# MassTransit (.NET) publishes AlertTriggeredMessage to a fanout exchange named
# after the message type. We bind our own durable queue to it.
EXCHANGE_NAME = "AssistantAPI.Infrastructure.Messaging.Messages:AlertTriggeredMessage"
QUEUE_NAME = "telegram.alerts"


def parse_alert_message(body: bytes) -> dict:
    """
    Extracts {alert_id, text} from a message body. Tolerates both the MassTransit
    envelope ({"message": {...}}) and a flat payload ({...}).
    """
    data = json.loads(body.decode())
    # MassTransit envelope: the payload is a nested object under "message".
    # Flat payload: the object itself, whose "message" is the reminder string.
    if isinstance(data, dict) and isinstance(data.get("message"), dict):
        payload = data["message"]
    else:
        payload = data if isinstance(data, dict) else {}
    return {"alert_id": payload.get("alertId"), "text": payload.get("message", "")}


async def _handle_message(bot, chat_id: int, body: bytes):
    try:
        alert = parse_alert_message(body)
        text = escape_markdown(alert["text"])
        await bot.send_message(
            chat_id=chat_id,
            text=f"🔔 *Lembrete:* {text}",
            parse_mode="MarkdownV2",
        )
        logger.info("Alert delivered: %s", alert["alert_id"])
    except Exception as e:
        logger.error("Failed to process alert: %s", e)


async def start_alert_consumer(bot, chat_id: int):
    """Long-running consumer with automatic reconnection (5s back-off)."""
    while True:
        try:
            connection = await aio_pika.connect_robust(
                host=settings.RABBITMQ_HOST,
                login=settings.RABBITMQ_USER,
                password=settings.RABBITMQ_PASSWORD,
            )
            async with connection:
                channel = await connection.channel()
                await channel.set_qos(prefetch_count=10)
                exchange = await channel.declare_exchange(
                    EXCHANGE_NAME, aio_pika.ExchangeType.FANOUT, durable=True
                )
                queue = await channel.declare_queue(QUEUE_NAME, durable=True)
                await queue.bind(exchange)
                logger.info("Alert consumer connected; waiting for messages...")

                async with queue.iterator() as iterator:
                    async for message in iterator:
                        async with message.process():
                            await _handle_message(bot, chat_id, message.body)
        except Exception as e:
            logger.error("RabbitMQ consumer disconnected: %s. Reconnecting in 5s...", e)
            await asyncio.sleep(5)
