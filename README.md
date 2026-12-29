# Order management API

[![CI](https://github.com/Loudininja/order-management-api/actions/workflows/ci.yml/badge.svg)](https://github.com/Loudininja/order-management-api/actions/workflows/ci.yml)

An order API and a shipping service that talk through events. Built with .NET 10, ASP.NET Core, Entity Framework Core, PostgreSQL and RabbitMQ.

```mermaid
flowchart LR
  Client -->|HTTP| Api[Orders API]
  Api -->|order and event, same transaction| OrdersDb[(orders)]
  OrdersDb -->|outbox| Publisher[Outbox publisher]
  Publisher -->|order.paid, order.cancelled| Broker{{RabbitMQ}}
  Broker --> Shipping[Shipping service]
  Shipping --> ShippingDb[(shipping)]
  Broker -->|failed messages| Dead[/Dead-letter queue/]
```

## Run it

Requires Docker.

```
docker compose up --build
```

- API documentation: http://localhost:5080/docs
- Shipments: http://localhost:5081/shipments/{orderId}
- RabbitMQ: http://localhost:15672 (user `orders`, password `orders`)

These passwords are for local use only.

## Try the flow

```
curl http://localhost:5080/products

curl -X POST http://localhost:5080/orders -H "Content-Type: application/json" \
  -d '{"customerId":"0197a000-0000-7000-8000-0000000000ff","items":[{"productId":"0197a000-0000-7000-8000-000000000001","quantity":2}]}'

curl -X POST http://localhost:5080/orders/{orderId}/payment
curl http://localhost:5081/shipments/{orderId}
```

| Request | What it does |
| --- | --- |
| `GET /products` | Lists the products |
| `POST /orders` | Places an order with the catalog prices |
| `GET /orders/{id}` | Returns an order with its items |
| `GET /orders` | Lists orders, with filters by customer and status |
| `POST /orders/{id}/payment` | Confirms the payment. A shipment is created |
| `POST /orders/{id}/cancellation` | Cancels the order and its shipment |

## How it is organized

| Project | Responsibility |
| --- | --- |
| `Orders.Domain` | Order rules and domain events. No external packages |
| `Orders.Application` | Use cases, and the interfaces they need |
| `Orders.Infrastructure` | PostgreSQL, outbox and RabbitMQ |
| `Orders.Api` | HTTP endpoints and error responses |
| `Orders.Contracts` | Events shared by the two services |
| `Shipping.Service` | Consumes the events. Has its own database |

## Decisions

**Outbox instead of publishing directly.** Saving an order and publishing to RabbitMQ are two operations, and the second can fail. The event is saved in the same transaction as the order, and a background service publishes it afterwards. If RabbitMQ is down, the API keeps working and the events wait in the database.

**Messages can arrive twice.** If the publisher stops after sending a message and before marking it, the message is sent again. The shipping service stores the id of each message in the same transaction as the shipment and ignores repeated ones.

**Failures do not block the queue.** A message that fails goes back to the queue up to five times. After that, or when its content is invalid, it goes to a dead-letter queue.

**Optimistic concurrency.** Two requests may try to pay the same order at once. PostgreSQL's `xmin` column is the row version: one request succeeds and the others receive `409 Conflict`.

**Reads and writes are separate.** Commands load the `Order` aggregate and go through its rules. Queries project directly to response models, without loading the aggregate. Handlers are plain classes, with no mediator library.

## Tests

```
dotnet test
```

Requires the .NET 10 SDK, and Docker for the integration tests.

- **Unit:** order rules, use cases, and the dependencies between layers
- **Integration:** both services running against real PostgreSQL and RabbitMQ containers, including parallel payments, repeated messages and the dead-letter queue
- **Smoke:** `smoke-test.sh` starts from the Docker Compose environment and follows one order until its shipment

## What a production version would add

Authentication, a payment provider, tracing between the services, cleanup of old outbox rows, and migrations applied by the deployment instead of at startup.
