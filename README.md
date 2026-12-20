# Cabeleleila Leila — Salão de Beleza

Sistema web completo (API REST + Frontend responsivo) desenvolvido exclusivamente para o **Cabeleleila Leila Salão de Beleza**, permitindo que clientes realizem agendamentos online de um ou mais serviços sem depender de marketplaces com concorrentes, enquanto a proprietária (**Leila**) gerencia a agenda diária, o catálogo de serviços, os horários de funcionamento e o desempenho semanal do negócio.

---

## Tecnologias Utilizadas

### Backend
- **C# / .NET 10** (`ASP.NET Core Web API`)
- **Entity Framework Core 10** + **SQL Server LocalDB**
- **Autenticação JWT Bearer** (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- **Criptografia de senhas** com `PasswordHasher<User>` (`Microsoft.AspNetCore.Identity`)
- **OpenAPI** (`Microsoft.AspNetCore.OpenApi`)
- **Tratamento global de exceções** padronizado em `ProblemDetails` (`RFC 7807`)

### Frontend
- **HTML5**, **CSS3** (design responsivo, badges semânticos por status, paleta personalizada e alternância entre **modo claro e modo escuro** com persistência da preferência do usuário)
- **JavaScript (ES Modules)** modularizado por responsabilidade (`api.js`, `auth.js`, `client.js`, `admin.js`, `dashboard.js`, `app.js`), servido diretamente pelo ASP.NET Core em `wwwroot/` (mesma origem, sem CORS)

### Testes Automatizados
- **xUnit 2.9** + **Moq 4.21** + **Coverlet** (33 testes unitários cobrindo todas as principais regras de negócio)

---

## Arquitetura e Estrutura do Projeto

O projeto segue separação em camadas visando clareza, testabilidade e manutenibilidade:

```text
Teste_Pratico/
├── API/
│   ├── Controllers/           # Endpoints REST (Auth, Treatments, BusinessHours, Appointments, Dashboard)
│   └── Middleware/            # ExceptionHandlingMiddleware (mapeamento global para ProblemDetails)
├── Application/
│   ├── DTOs/                  # Records de entrada (Requests) e saída (Responses) por módulo
│   ├── Interfaces/
│   │   └── IServices/         # Contratos da camada de aplicação
│   └── Services/              # Regras de negócio (Auth, Treatment, BusinessHour, Appointment, Dashboard)
├── Domain/
│   ├── Entities/              # User, Treatment, Appointment, AppointmentItem, BusinessHour
│   ├── Enums/                 # Role, AppointmentStatus, ItemStatus
│   └── IRepositories/         # Contratos de persistência
├── Infrastructure/
│   ├── Data/                  # Context (EF Core) e DbInitializer (seed inicial)
│   ├── Migrations/            # Histórico de migrations do Entity Framework Core
│   └── Repositories/          # Implementações concretas com EF Core
├── Properties/                # launchSettings.json (perfis HTTP/HTTPS locais)
├── wwwroot/                   # Frontend SPA responsivo (index.html, css/styles.css, js/*.js)
├── Docs/                      # Levantamento de Requisitos.pdf
├── Teste_Pratico.Tests/       # Projeto de testes unitários (xUnit + Moq)
└── Program.cs                 # Configuração de DI, JWT, migrations/seed automáticos e arquivos estáticos
```

---

## Modelagem de Dados

```mermaid
erDiagram
    USER ||--o{ APPOINTMENT : realiza
    APPOINTMENT ||--|{ APPOINTMENT_ITEM : contem
    TREATMENT ||--o{ APPOINTMENT_ITEM : referencia

    USER {
        guid Id PK
        string Name
        string Email UK
        string Phone
        string HashedPassword
        datetime CreatedAt
        int Role
    }

    TREATMENT {
        guid Id PK
        string BeautyTreatment
        string Description
        decimal Price
        int Duration
        bool IsActive
    }

    APPOINTMENT {
        guid Id PK
        guid UserId FK
        datetime ServiceDate
        datetime CreatedAt
        int Status
    }

    APPOINTMENT_ITEM {
        guid Id PK
        guid AppointmentId FK
        guid TreatmentId FK
        int Status
        decimal PriceSnapshot
        int DurationSnapshot
    }

    BUSINESS_HOUR {
        guid Id PK
        int DayOfWeek
        time StartTime
        time EndTime
    }
```

- **`AppointmentItem`** armazena `PriceSnapshot` e `DurationSnapshot` no momento do agendamento, preservando o histórico financeiro e de duração mesmo se a Leila alterar o preço ou a duração de um serviço no futuro.
- **`BusinessHour`** modela **1 registro por turno**, permitindo múltiplos intervalos no mesmo dia (ex.: manhã e tarde com intervalo de almoço) e dias fechados (sem turnos cadastrados).

---

## Regras de Negócio e Funcionalidades

### Visitante (Deslogado)
- **Vitrine exclusiva do salão**: lista os serviços ativos diretamente na tela inicial (`GET /api/treatments`).
- **Cadastro e Login**: criação de conta de cliente (`Role.Customer`) com senha criptografada por hash e autenticação via token JWT.

### Área da Cliente (`Role.Customer`)
- **Agendamento de múltiplos serviços**: seleção de um ou mais tratamentos ativos com cálculo em tempo real de preço e duração totais.
- **Validação de expediente e conflitos**:
  - Valida data futura, disponibilidade de agenda (sem sobreposição com agendamentos ativos) e expediente do salão convertido para o fuso de Brasília (`America/Sao_Paulo`), garantindo que o atendimento começa e termina no mesmo dia dentro de um turno cadastrado.
  - Exibe um quadro informativo com os horários de funcionamento do salão ao lado do seletor de data/hora.
- **Unificação semanal inteligente**:
  - Ao escolher a data, consulta automaticamente se já existe outro agendamento ativo da cliente na mesma semana (segunda a domingo).
  - Caso exista, destaca um aviso informativo com botão **"Unificar na data do primeiro agendamento"**, que mescla os novos serviços ao primeiro agendamento da semana (via `PUT`) evitando duplicidades e conflitos de horário.
- **Histórico com filtro por período**: exibe detalhes de cada serviço (status individual, `priceSnapshot` e `durationSnapshot`).
- **Regra dos 2 dias**: alterações e cancelamentos online pela cliente são permitidos somente com **2 dias ou mais de antecedência** (`canClientEdit`). Fora desse prazo, os botões ficam bloqueados com orientação clara para contato por telefone com o salão.

### Área da Leila (`Role.Admin`)
- **Agenda Operacional**:
  - Listagem de todos os agendamentos com filtros opcionais de período e status, exibindo nome e telefone da cliente.
  - **Confirmar agendamento** pendente (`Pending` → `Confirmed`).
  - **Alterar e cancelar agendamentos** (atendendo ligações de clientes, **inclusive com menos de 2 dias de antecedência e fora do expediente padrão**).
  - **Status individual por serviço**: alteração de cada item (`Agendado`, `Em andamento`, `Concluído`, `Cancelado`), com sincronização automática do status geral do agendamento quando todos os itens atingem estado final (`Completed` ou `Cancelled`).
- **Desempenho Semanal (Dashboard)**:
  - Navegação entre semanas (anterior, atual e próxima).
  - Indicadores consolidados: total de agendamentos, contagem por status, taxa de conclusão (`%` sobre não cancelados), faturamento realizado (`R$` via `PriceSnapshot`), faturamento previsto (`R$`) e ranking dos **Top 5 serviços mais solicitados**.
- **Catálogo de Serviços**: CRUD completo (criar, editar nome/descrição/preço/duração e ativar/inativar serviços).
- **Horários de Funcionamento**: gestão visual dos 7 dias da semana para adicionar e remover turnos, com validação de intervalo (`StartTime < EndTime`) e bloqueio de turnos sobrepostos.

---

## Endpoints da API

### Autenticação (`/api/auth`)
| Método | Rota | Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Público | Cadastra uma nova cliente e retorna JWT + dados do usuário |
| `POST` | `/api/auth/login` | Público | Autentica cliente ou administradora e retorna JWT |

### Serviços / Tratamentos (`/api/treatments`)
| Método | Rota | Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/treatments` | Público | Lista serviços ativos |
| `GET` | `/api/treatments/{id}` | Público* | Detalhes de um serviço (*inativos apenas para `Admin`) |
| `GET` | `/api/treatments/all` | `Admin` | Lista todos os serviços (ativos e inativos) |
| `POST` | `/api/treatments` | `Admin` | Cadastra um novo serviço |
| `PUT` | `/api/treatments/{id}` | `Admin` | Edita dados e status ativo/inativo de um serviço |

### Horários de Funcionamento (`/api/business-hours`)
| Método | Rota | Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/business-hours` | Público | Lista os turnos de funcionamento ordenados por dia e horário |
| `POST` | `/api/business-hours` | `Admin` | Adiciona um turno em um dia da semana (bloqueia sobreposições) |
| `DELETE` | `/api/business-hours/{id}` | `Admin` | Remove um turno cadastrado |

### Agendamentos (`/api/appointments`)
| Método | Rota | Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/appointments` | Autenticado | Cria agendamento com 1 ou mais serviços ativos |
| `GET` | `/api/appointments/{id}` | Dono ou `Admin` | Consulta detalhes de um agendamento |
| `GET` | `/api/appointments/mine` | Autenticado | Histórico da cliente filtrado por `startDate` e `endDate` |
| `GET` | `/api/appointments/same-week-suggestion` | Autenticado | Verifica se há agendamento ativo na mesma semana (`serviceDate`) |
| `PUT` | `/api/appointments/{id}` | Dono (≥ 2 dias) ou `Admin` | Altera data/horário e serviços do agendamento |
| `DELETE` | `/api/appointments/{id}` | Dono (≥ 2 dias) ou `Admin` | Cancela o agendamento e seus itens não concluídos |
| `GET` | `/api/appointments/all` | `Admin` | Lista todos os agendamentos com filtros (`startDate`, `endDate`, `status`) |
| `POST` | `/api/appointments/{id}/confirm` | `Admin` | Confirma um agendamento pendente |
| `PATCH` | `/api/appointments/items/{itemId}/status` | `Admin` | Atualiza o status individual de um serviço do agendamento |

### Dashboard Gerencial (`/api/dashboard`)
| Método | Rota | Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/dashboard/weekly` | `Admin` | Retorna métricas consolidadas da semana (`referenceDate` opcional) |

---

## Como Executar o Projeto Localmente

### Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- **SQL Server LocalDB** (instalado junto ao Visual Studio ou SQL Server Express LocalDB)

### 1. Configurar a chave secreta do JWT
Por segurança, a chave JWT não fica versionada em `appsettings.json`. Antes de rodar a aplicação, configure a variável de ambiente `Jwt__Secret` com pelo menos **32 bytes**:

**PowerShell:**
```powershell
$env:Jwt__Secret = "ChaveSecretaLocalParaExecucaoDoSalaoDaLeila2026!"
```

**CMD:**
```cmd
set Jwt__Secret=ChaveSecretaLocalParaExecucaoDoSalaoDaLeila2026!
```

**Linux / macOS (Bash):**
```bash
export Jwt__Secret="ChaveSecretaLocalParaExecucaoDoSalaoDaLeila2026!"
```

> **Alternativa (persistente em desenvolvimento):**
> ```bash
> dotnet user-secrets init
> dotnet user-secrets set "Jwt:Secret" "ChaveSecretaLocalParaExecucaoDoSalaoDaLeila2026!"
> ```

### 2. Executar a aplicação
Na raiz do repositório:
```bash
dotnet run
```

Ao iniciar, a aplicação executa automaticamente:
1. **Migrations do EF Core** (`context.Database.MigrateAsync()`), criando o banco `Teste_Pratico` no `(localdb)\MSSQLLocalDB`.
2. **Seed inicial** (`DbInitializer.InitializeAsync()`):
   - Conta administrativa da Leila (`Admin`):
     - **E-mail:** `leilacabeleleila@gmail.com`
     - **Senha:** `123456`
   - 7 serviços iniciais (*Corte, Escova, Coloração, Manicure, Pedicure, Hidratação e Design de Sobrancelhas*).
   - Expediente padrão: **Terça a Sexta** (`08:00–12:00` e `13:30–19:00`), **Sábado** (`08:00–12:00` e `13:00–17:00`), **Domingo e Segunda** fechados.

### 3. Acessar no navegador
- **Frontend (aplicação web):** `http://localhost:5008`
- **Documento OpenAPI (em Development):** `http://localhost:5008/openapi/v1.json`
- **Opcional (HTTPS):** execute `dotnet run --launch-profile https` para acessar em `https://localhost:7122` (e `https://localhost:7122/openapi/v1.json`).

---

## Como Executar os Testes Unitários

Na raiz do projeto, execute:
```bash
dotnet test Teste_Pratico.slnx
```

### Cobertura da Suíte de Testes (33 testes)
- **[AppointmentServiceTests.cs](Teste_Pratico.Tests/AppointmentServiceTests.cs)** (17 testes): criação com múltiplos serviços e snapshots, data no passado, conflito de agenda, serviço inativo, sugestão semanal (com e sem agendamentos), trava de 2 dias (edição e cancelamento pela cliente), permissão entre clientes, liberação para a Leila (Admin) fora do prazo e fora do expediente, confirmação, sincronização de status geral (`Completed` / `Cancelled`), dia fechado e serviço ultrapassando o fim do turno.
- **[BusinessHourServiceTests.cs](Teste_Pratico.Tests/BusinessHourServiceTests.cs)** (4 testes): criação de turno válido, validação `StartTime < EndTime`, bloqueio de sobreposição no mesmo dia e remoção de turno inexistente.
- **[DashboardServiceTests.cs](Teste_Pratico.Tests/DashboardServiceTests.cs)** (2 testes): cálculo completo de métricas semanais (contagens, taxa de conclusão, receitas usando `PriceSnapshot` e ranking de serviços) e semana vazia sem divisão por zero.
- **[AuthServiceTests.cs](Teste_Pratico.Tests/AuthServiceTests.cs)** (5 testes): cadastro com hash de senha, `Role.Customer` e JWT válido, e-mail duplicado, login válido, senha incorreta e e-mail inexistente.
- **[TreatmentServiceTests.cs](Teste_Pratico.Tests/TreatmentServiceTests.cs)** (5 execuções): validações de preço e duração `<= 0` e atualização de serviço inexistente.

---

## Documentação Complementar
- [Levantamento de Requisitos (PDF)](Docs/Levantamento%20de%20Requisitos.pdf)
