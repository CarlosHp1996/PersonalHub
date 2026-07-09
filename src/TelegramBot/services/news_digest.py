# services/news_digest.py
import logging

import httpx

from config import settings

logger = logging.getLogger(__name__)


async def get_top_news(topic: str = "mercado financeiro", lang: str = "pt", limit: int = 3) -> list[dict]:
    """
    Returns up to `limit` headlines as [{"title", "source"}].
    Tries GNews first, falls back to NewsAPI, and returns [] if neither is
    configured or both fail — the morning report must never crash on news.
    """
    if settings.GNEWS_API_KEY:
        try:
            return await _fetch_gnews(topic, lang, limit)
        except Exception as e:
            logger.warning("GNews failed, falling back to NewsAPI: %s", e)

    if settings.NEWSAPI_KEY:
        try:
            return await _fetch_newsapi(topic, lang, limit)
        except Exception as e:
            logger.warning("NewsAPI failed: %s", e)

    return []


async def _fetch_gnews(topic: str, lang: str, limit: int) -> list[dict]:
    url = "https://gnews.io/api/v4/search"
    params = {
        "q": topic,
        "lang": lang,
        "country": "br",
        "max": limit,
        "apikey": settings.GNEWS_API_KEY,
    }
    async with httpx.AsyncClient(timeout=10.0) as client:
        response = await client.get(url, params=params)
        response.raise_for_status()
        articles = response.json().get("articles", [])
        return [{"title": a["title"], "source": a["source"]["name"]} for a in articles[:limit]]


async def _fetch_newsapi(topic: str, lang: str, limit: int) -> list[dict]:
    url = "https://newsapi.org/v2/everything"
    params = {
        "q": topic,
        "language": lang,
        "pageSize": limit,
        "sortBy": "publishedAt",
        "apiKey": settings.NEWSAPI_KEY,
    }
    async with httpx.AsyncClient(timeout=10.0) as client:
        response = await client.get(url, params=params)
        response.raise_for_status()
        articles = response.json().get("articles", [])
        return [{"title": a["title"], "source": a["source"]["name"]} for a in articles[:limit]]
