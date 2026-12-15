import type { NextConfig } from "next";
const backendUrl = process.env.BACKEND_URL ?? "http://localhost:5189";

const nextConfig: NextConfig = {
  reactStrictMode: true,
  turbopack: {
    root: process.cwd(),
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
