# Thành phần chính của solution QTKD (Tuần 05)

```mermaid
flowchart LR
    C[Swagger / Postman] -->|HTTP| CT[Controllers<br/>CustomersController<br/>ContractsController]
    CT --> S[Services<br/>CustomerService<br/>ContractService]
    S --> DB[QtkdDbContext<br/>EF Core]
    DB -->|Npgsql| PG[(PostgreSQL<br/>qtkd_db)]
    E[Entities<br/>Customer, Contract,<br/>PriceList, PriceItem] -.-> DB
    D[DTOs] -.-> CT
```

```mermaid
erDiagram
    CUSTOMER ||--o{ CONTRACT : "có"
    PRICELIST ||--o{ PRICEITEM : "gồm"
    CUSTOMER { int Id PK
        string Name
        string Status }
    CONTRACT { int Id PK
        string ContractNo UK
        int CustomerId FK
        date StartDate
        date EndDate
        string Status }
    PRICELIST { int Id PK
        string Name
        date EffectiveDate }
    PRICEITEM { int PriceListId PK
        string ServiceCode PK
        decimal UnitPrice }
```
