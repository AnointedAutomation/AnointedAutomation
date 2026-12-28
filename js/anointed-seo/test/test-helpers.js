// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { createServer } from "node:net";

export function stubFetch(pages, onChange) {
  return async (url, init = {}) => {
    const accept = init.headers?.accept;
    if (onChange) {
      onChange(url, accept);
    }
    const key = accept ? `${url} ${accept}` : url;
    const answer = pages[key] ?? pages[url];
    if (!answer) {
      return new Response("not found", { status: 404, headers: { "content-type": "text/plain" } });
    }
    return new Response(answer.body, {
      status: answer.status ?? 200,
      headers: {
        "content-type": answer.contentType ?? "text/html",
        ...(answer.vary ? { vary: answer.vary } : {}),
      },
    });
  };
}

export const sharedSiteFiles = {
  "https://example.com/sitemap.xml": {
    body: `<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/</loc></url></urlset>`,
    contentType: "application/xml",
  },
  "https://example.com/llms.txt": { body: "# Example\n\n> Pricing and docs.\n", contentType: "text/plain" },
  "https://example.com/llms.json": { body: '{"title":"Example"}', contentType: "application/json" },
  "https://example.com/openai.json": { body: '{"products":[]}', contentType: "application/json" },
  "https://example.com/ text/markdown": {
    body: "# Example\n",
    contentType: "text/markdown; charset=utf-8",
    vary: "Accept",
  },
};

/**
 * Starts a loopback server and a resolver that answers public first, then loopback, so a test can prove a
 * rebinding host is refused before any connection reaches the server.
 */
export async function startRebindTarget() {
  let connections = 0;
  const server = createServer((socket) => {
    connections += 1;
    socket.destroy();
  });
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const { port } = server.address();
  let lookups = 0;
  const resolveHost = async () => {
    lookups += 1;
    return lookups === 1 ? ["93.184.216.34"] : ["127.0.0.1"];
  };
  return {
    port,
    resolveHost,
    get connections() {
      return connections;
    },
    get lookups() {
      return lookups;
    },
    close: () => new Promise((resolve) => server.close(resolve)),
  };
}

// Jesus is King ✝️