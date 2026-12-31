import type { NextConfig } from "next";
const backendUrl = process.env.BACKEND_URL ?? "http://localhost:5189";

const nextConfig: NextConfig = {
  reactStrictMode: true,
  ...(process.env.NEXT_STANDALONE === "1" ? { output: "standalone" as const } : {}),
  turbopack: {
    root: process.cwd(),
    },
    redirects() {
    return [{ source: "/tranding", destination: "/trending", permanent: true }];
  },
  async rewrites() {
    return [
        {
            source: "/api/:path*",
            destination: `${backendUrl}/api/:path*`,
        },
    ];
    },
};

export default nextConfig;
