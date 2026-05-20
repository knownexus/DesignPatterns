#!/usr/bin/env bash
# Quick-start script: runs backend and frontend concurrently
set -e

echo "==> Starting C# backend on :5000 ..."
cd src/DesignPatterns.Web
dotnet run &
BACKEND_PID=$!

echo "==> Installing frontend deps and starting Vite on :3000 ..."
cd ../../frontend
npm install
npm run dev &
FRONTEND_PID=$!

echo ""
echo "  Backend  → http://localhost:5000"
echo "  Frontend → http://localhost:3000"
echo ""
echo "Press Ctrl+C to stop both"
wait $BACKEND_PID $FRONTEND_PID
