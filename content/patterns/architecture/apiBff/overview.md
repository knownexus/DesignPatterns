An API Gateway is a single entry point that routes requests to downstream services, handles cross-cutting concerns (auth, rate limiting, SSL termination), and composes responses.

The Backend for Frontend (BFF) pattern extends this: instead of one generic gateway, you build a specific backend for each client type. A mobile BFF returns compact payloads; a web BFF returns richer data. Each BFF is owned by the frontend team that uses it.

In .NET, YARP (Yet Another Reverse Proxy) is the recommended library for building API Gateways and BFFs.