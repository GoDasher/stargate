# Stargate API: architecture (as given, v0.0.4)

These diagrams describe the code **as it was received**, before any changes. Items marked ⚠
are things the code actually does that look wrong. They're recorded here so the diagrams stay
accurate, and they're candidates for the fix list.

## 1. Components and request flow

```mermaid
flowchart LR
    client(["HTTP client<br/>(Swagger UI in Development)"])

    subgraph api["StargateAPI (ASP.NET Core 8, controllers)"]
        direction LR

        subgraph controllers["Controllers"]
            pc["PersonController<br/>GET /Person<br/>GET /Person/{name}<br/>POST /Person  (body: name string)"]
            adc["AstronautDutyController<br/>GET /AstronautDuty/{name}<br/>POST /AstronautDuty  (body: CreateAstronautDuty)"]
            ext["ControllerBaseExtensions.GetResponse<br/>BaseResponse.ResponseCode → HTTP status"]
        end

        mediator{{"MediatR IMediator.Send"}}

        subgraph business["Business"]
            subgraph queries["Queries (read: Dapper, raw SQL)"]
                qPeople["GetPeopleHandler"]
                qByName["GetPersonByNameHandler"]
                qDuties["GetAstronautDutiesByNameHandler<br/>⚠ not called by any controller"]
            end
            subgraph commands["Commands (write: EF Core)"]
                prePerson["CreatePersonPreProcessor<br/>rejects duplicate name<br/>⚠ not registered explicitly"]
                hPerson["CreatePersonHandler"]
                preDuty["CreateAstronautDutyPreProcessor<br/>person must exist,<br/>no duplicate title + start date"]
                hDuty["CreateAstronautDutyHandler<br/>reads with Dapper, writes with EF Core"]
            end
        end

        ctx[("StargateContext (EF Core DbContext)<br/>DbSets: People, AstronautDetails, AstronautDuties<br/>+ Connection for Dapper")]
    end

    db[("SQLite<br/>starbase.db")]

    client --> pc
    client --> adc
    pc --> mediator
    adc --> mediator
    pc -.-> ext
    adc -.-> ext

    mediator -- "GetPeople" --> qPeople
    mediator -- "GetPersonByName" --> qByName
    mediator -. "GetAstronautDutiesByName<br/>(never sent)" .-> qDuties
    mediator -- "CreatePerson" --> prePerson --> hPerson
    mediator -- "CreateAstronautDuty" --> preDuty --> hDuty

    qPeople --> ctx
    qByName --> ctx
    qDuties --> ctx
    prePerson --> ctx
    hPerson --> ctx
    preDuty --> ctx
    hDuty --> ctx
    ctx --> db
```

| Endpoint | MediatR request sent | Handler | Data access |
|---|---|---|---|
| `GET /Person` | `GetPeople` | `GetPeopleHandler` | Dapper: `Person` LEFT JOIN `AstronautDetail` |
| `GET /Person/{name}` | `GetPersonByName` | `GetPersonByNameHandler` | Dapper, name interpolated into SQL ⚠ |
| `POST /Person` | `CreatePerson` | `CreatePersonPreProcessor` → `CreatePersonHandler` | EF Core insert |
| `GET /AstronautDuty/{name}` | `GetPersonByName` ⚠ (should be `GetAstronautDutiesByName`) | `GetPersonByNameHandler` | Dapper |
| `POST /AstronautDuty` | `CreateAstronautDuty` | `CreateAstronautDutyPreProcessor` → `CreateAstronautDutyHandler` | Dapper reads + EF Core writes |

There's no endpoint for **updating** a person, although the README requires "Add/update a person by name".

## 2. Data model

```mermaid
erDiagram
    Person ||--o| AstronautDetail : "current astronaut info (0..1)"
    Person ||--o{ AstronautDuty : "duty history (0..n)"

    Person {
        int Id PK
        string Name "unique by rule; no DB constraint"
    }
    AstronautDetail {
        int Id PK
        int PersonId FK
        string CurrentRank
        string CurrentDutyTitle
        datetime CareerStartDate
        datetime CareerEndDate "nullable"
    }
    AstronautDuty {
        int Id PK
        int PersonId FK
        string Rank
        string DutyTitle
        datetime DutyStartDate
        datetime DutyEndDate "nullable; null = current duty"
    }
```

`PersonAstronaut` (in `Business/Dtos`) is the read model returned by the person queries. It's a
`Person` row LEFT JOINed with its `AstronautDetail` row.

## 3. POST /AstronautDuty (the most complex flow)

```mermaid
sequenceDiagram
    autonumber
    actor C as Client
    participant AC as AstronautDutyController
    participant M as MediatR
    participant P as CreateAstronautDutyPreProcessor
    participant H as CreateAstronautDutyHandler
    participant DB as StargateContext / SQLite

    C->>AC: POST /AstronautDuty {name, rank, dutyTitle, dutyStartDate}
    Note over AC: ⚠ no try/catch here, unlike the other actions
    AC->>M: Send(CreateAstronautDuty)
    M->>P: Process(request)
    P->>DB: EF: People where Name == name
    alt person not found
        P-->>C: throws BadHttpRequestException("Bad Request")
    end
    P->>DB: EF: AstronautDuties where DutyTitle and DutyStartDate match
    Note over P: ⚠ duplicate check ignores PersonId
    alt duplicate duty
        P-->>C: throws BadHttpRequestException("Bad Request")
    end
    M->>H: Handle(request)
    H->>DB: Dapper: SELECT Person (name interpolated into SQL ⚠)
    H->>DB: Dapper: SELECT AstronautDetail for person
    alt no AstronautDetail yet
        H->>H: new detail: title, rank, CareerStartDate = start date
        Note over H: RETIRED → CareerEndDate = start date<br/>⚠ rule says start date − 1 day
    else detail exists
        H->>H: update title and rank
        Note over H: RETIRED → CareerEndDate = start date − 1 day
    end
    H->>DB: Dapper: latest AstronautDuty for person
    opt previous duty exists
        H->>H: previous.DutyEndDate = start date − 1 day
    end
    H->>DB: EF: add new AstronautDuty (DutyEndDate = null), SaveChanges
    H-->>AC: CreateAstronautDutyResult {Id}
    AC-->>C: 200 + BaseResponse body
```

## Patterns in use

- **CQRS-style split with MediatR:** one request class and one handler per use case, split into
  `Commands` (writes) and `Queries` (reads).
- **MediatR pre-processors** (`IRequestPreProcessor<T>`) used for validation before handlers run.
- **Result objects:** every result derives from `BaseResponse` (`Success`, `Message`,
  `ResponseCode`), and `GetResponse` maps `ResponseCode` to the HTTP status.
- **EF Core** for the schema, migrations and writes. **Dapper** over the same connection for reads.
- **Fluent configuration** with one `IEntityTypeConfiguration<T>` per entity, applied by assembly scan.
