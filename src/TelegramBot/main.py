# main.py
import asyncio
import logging
import sys
from telegram.ext import Application, ApplicationBuilder, CommandHandler
from bot.handlers import (
    bill_handler,
    start_handler,
    market_handler,
    weather_handler,
    report_handler,
    reminder_handler,
)
from scheduler.jobs import setup_scheduler
from consumers.alert_consumer import start_alert_consumer
from config import settings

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

    logger.info("Telegram Bot started. Polling...")
    # run_polling() is a synchronous blocking method that manages the asyncio loop internally
    app.run_polling()

if __name__ == "__main__":
    try:
        main()
    except (KeyboardInterrupt, SystemExit):
        logger.info("Bot stopped.")
