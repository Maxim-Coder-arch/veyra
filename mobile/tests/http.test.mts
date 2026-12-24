import assert from "node:assert/strict";
import { registerHooks } from "node:module";
import test from "node:test";

import axios, { AxiosError, type AxiosResponse, type InternalAxiosRequestConfig } from "axios";

const storage = encodeURIComponent(`
  const data = new Map();
  export default {
    multiSet: async (entries) => { for (const [k, v] of entries) data.set(k, v); },
    multiGet: async (keys) => keys.map(k => [k, data.get(k) ?? null]),
  };
`);
const hooks = registerHooks({
  resolve(specifier, context, nextResolve) {
    if (specifier === "@react-native-async-storage/async-storage")
      return { url: `data:text/javascript,${storage}`, shortCircuit: true };
    if (specifier === "react-native")
      return { url: "data:text/javascript,export const Platform = { OS: 'android' };", shortCircuit: true };
    return nextResolve(specifier, context);
  },
});
const { api, ApiError, endSession, getAccessToken, readStoredSession, refreshSession, setAccessToken } =
  await import("../src/shared/api/http.ts");
hooks.deregister();

function response(config: InternalAxiosRequestConfig, status: number, data: unknown = null): AxiosResponse {
  return { config, status, data, statusText: String(status), headers: {} };
}

function unauthorized(config: InternalAxiosRequestConfig): never {
  throw new AxiosError("unauthorized", "ERR_BAD_REQUEST", config, undefined, response(config, 401));
}

test("shares refresh, replays bearer requests and persists the new token", async () => {
  setAccessToken("expired");
  let refreshes = 0;
  let requests = 0;
  api.defaults.adapter = async (config) => {
    if (config.url === "/api/auth/refresh") {
      refreshes++;
      return response(config, 200, { accessToken: "renewed", expiresAt: "2030-01-01" });
    }
    requests++;
    if (config.headers.get("Authorization") !== "Bearer renewed") unauthorized(config);
    return response(config, 200);
  };
  await Promise.all([api.get("/a"), api.get("/b"), api.get("/c")]);
  assert.equal(refreshes, 1);
  assert.equal(requests, 6);
  assert.equal((await readStoredSession()).token, "renewed");
});

test("keeps the session on transient network failures and preserves cancellation", async () => {
  setAccessToken("active");
  api.defaults.adapter = async (config) => {
    if (config.url === "/api/auth/refresh") throw new AxiosError("offline", "ERR_NETWORK", config);
    unauthorized(config);
  };
  await assert.rejects(api.get("/a"), (error) => error instanceof ApiError && error.status === 0);
  assert.equal(getAccessToken(), "active");
  const controller = new AbortController();
  controller.abort();
  await assert.rejects(api.get("/a", { signal: controller.signal }), axios.isCancel);
});

test("logout waits for cookie rotation and never reinstates the old token", async () => {
  setAccessToken("old");
  let deliver!: () => void;
  const rotation = new Promise<void>((resolve) => { deliver = resolve; });
  const calls: string[] = [];
  api.defaults.adapter = async (config) => {
    calls.push(config.url!);
    if (config.url === "/api/auth/refresh") {
      await rotation;
      return response(config, 200, { accessToken: "stale" });
    }
    return response(config, 200);
  };
  const original = refreshSession();
  const rejected = assert.rejects(original, axios.isCancel);
  const logout = endSession();
  assert.equal(getAccessToken(), null);
  deliver();
  await Promise.all([rejected, logout]);
  assert.deepEqual(calls, ["/api/auth/refresh", "/api/auth/logout"]);
  assert.equal((await readStoredSession()).signedOut, true);
});

test("does not try to refresh a guest request", async () => {
  setAccessToken(null);
  const urls: (string | undefined)[] = [];
  api.defaults.adapter = async (config) => { urls.push(config.url); unauthorized(config); };
  await assert.rejects(api.get("/guest"), (error) => error instanceof ApiError && error.status === 401);
  assert.deepEqual(urls, ["/guest"]);
});

test("discards a successful response from an earlier account", async () => {
  setAccessToken("first");
  let deliver!: () => void;
  const release = new Promise<void>((resolve) => { deliver = resolve; });
  api.defaults.adapter = async (config) => {
    await release;
    return response(config, 200, { value: "private" });
  };
  const existing = api.get("/account");
  const canceled = assert.rejects(existing, axios.isCancel);
  setAccessToken("second");
  deliver();
  await canceled;
});
