# main.py
import asyncio
import logging
import sys

from telegram.ext import Application, ApplicationBuilder, CommandHandler

from bot.handlers import (
    bill_handler,
    market_handler,
    polymarket_handler,
    reminder_handler,
    report_handler,
    start_handler,
    weather_handler,
)
from config import settings
from consumers.alert_consumer import start_alert_consumer
from scheduler.jobs import setup_scheduler
from services.polymarket_tracker import PolymarketTracker
from services.polymarket_tracker import is_configured as polymarket_configured

logging.basicConfig(
    format="%(asctime)s - %(name)s - %(levelname)s - %(message)s",
    level=logging.INFO,
    handlers=[
        logging.StreamHandler(sys.stdout)
    ]
)
logger = logging.getLogger(__name__)

async def _post_init(app: Application):
    """Runs once the event loop is up: start the scheduler and the RabbitMQ consumer."""
    scheduler = setup_scheduler(app.bot)
    scheduler.start()
    app.bot_data["scheduler"] = scheduler
    logger.info("Morning report scheduler started.")

    # Background RabbitMQ consumer for alert/reminder notifications.
    app.bot_data["alert_consumer"] = asyncio.create_task(
        start_alert_consumer(app.bot, settings.TELEGRAM_CHAT_ID)
    )
    logger.info("Alert consumer task started.")

    # Polymarket tracker: always started, but it no-ops (logs a warning and
    # returns) when credentials aren't configured — commands then report
    # "indisponível" instead of crashing. Postgres persistence is best-effort:
    # if the pool can't be created, the tracker still caches to Redis.
    import redis.asyncio as aioredis

    redis_client = aioredis.Redis(host=settings.REDIS_HOST, port=settings.REDIS_PORT, decode_responses=True)
    db_pool = None
    if polymarket_configured():
        try:
            import asyncpg

            db_pool = await asyncpg.create_pool(settings.POSTGRES_DSN)
        except Exception as e:
            logger.warning("Polymarket tracker: could not connect to Postgres, cache-only mode: %s", e)

    tracker = PolymarketTracker(redis_client, db_pool)
    app.bot_data["polymarket_tracker"] = tracker
    app.bot_data["polymarket_task"] = asyncio.create_task(tracker.start())
    logger.info("Polymarket tracker task started (configured=%s).", polymarket_configured())

def main():
    logger.info("Initializing Telegram Bot...")

    app = ApplicationBuilder().token(settings.TELEGRAM_BOT_TOKEN).post_init(_post_init).build()

    # Register handlers
    app.add_handler(CommandHandler("start", start_handler.handle))
    app.add_handler(CommandHandler("help", start_handler.handle))
    app.add_handler(CommandHandler("bills", bill_handler.list_bills))
    app.add_handler(CommandHandler("addbill", bill_handler.add_bill))
    app.add_handler(CommandHandler("market", market_handler.market_summary))
    app.add_handler(CommandHandler("crypto", market_handler.crypto))
    app.add_handler(CommandHandler("dollar", market_handler.dollar))
    app.add_handler(CommandHandler("weather", weather_handler.current_weather))
    app.add_handler(CommandHandler("report", report_handler.send_report))
    app.add_handler(CommandHandler("reminder", reminder_handler.create_reminder))
    app.add_handler(CommandHandler("polymarket", polymarket_handler.portfolio_summary))
    app.add_handler(CommandHandler("positions", polymarket_handler.list_positions))
    app.add_handler(CommandHandler("pnl", polymarket_handler.pnl_summary))
    app.add_handler(CommandHandler("trades", polymarket_handler.recent_trades))

    logger.info("Telegram Bot started. Polling...")
    # run_polling() is a synchronous blocking method that manages the asyncio loop internally
    app.run_polling()

if __name__ == "__main__":
    try:
        main()
    except (KeyboardInterrupt, SystemExit):
        logger.info("Bot stopped.")
