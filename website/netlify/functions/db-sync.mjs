import { getStore } from "@netlify/blobs";

const SYNC_KEY = process.env.TRUSTBANK_SYNC_KEY || "TRUSTBANK_SYNC_KEY_2026";

export async function handler(event) {
  try {
    const headersIn = event.headers || {};
    const key =
      headersIn["x-trustbank-key"] ||
      headersIn["X-Trustbank-Key"] ||
      "";
    if (key !== SYNC_KEY) {
      return { statusCode: 401, body: "Unauthorized" };
    }

    const store = getStore("trustbank-data");
    const method = (event.httpMethod || "GET").toUpperCase();

    if (method === "GET") {
      const metaRaw = await store.get("meta.json", { type: "text" });
      let version = "0";
      if (metaRaw) {
        try {
          version = String(JSON.parse(metaRaw).version || "0");
        } catch (_) {}
      }

      const data = await store.get("TrustBank.db", { type: "arrayBuffer" });
      if (!data) {
        return { statusCode: 404, body: "No database yet" };
      }

      return {
        statusCode: 200,
        headers: {
          "Content-Type": "application/octet-stream",
          "X-TrustBank-Version": version,
          "Cache-Control": "no-store",
        },
        isBase64Encoded: true,
        body: Buffer.from(data).toString("base64"),
      };
    }

    if (method === "PUT") {
      const raw = event.isBase64Encoded
        ? Buffer.from(event.body || "", "base64")
        : Buffer.from(event.body || "", "binary");
      if (!raw || raw.length < 50) {
        return { statusCode: 400, body: "Empty body" };
      }

      const version =
        headersIn["x-trustbank-version"] ||
        headersIn["X-Trustbank-Version"] ||
        String(Date.now());

      await store.set("TrustBank.db", raw);
      await store.set(
        "meta.json",
        JSON.stringify({
          version,
          updatedAt: new Date().toISOString(),
          bytes: raw.length,
        })
      );

      return {
        statusCode: 200,
        headers: {
          "Content-Type": "application/json",
          "X-TrustBank-Version": String(version),
        },
        body: JSON.stringify({ ok: true, version }),
      };
    }

    return { statusCode: 405, body: "Method Not Allowed" };
  } catch (err) {
    return {
      statusCode: 500,
      body: "Sync error: " + (err && err.message ? err.message : String(err)),
    };
  }
}
