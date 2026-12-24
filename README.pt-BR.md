<p align="center">
  <img src="docs/banner.png" alt="Kane, leilão em tempo real. Feito por Mirai Code." width="100%">
</p>

[English](README.md) · [Demo ao vivo](https://kane.miraicode.dev)

Kane é um leilão ao vivo: vários participantes dão lances no mesmo item ao mesmo tempo, e o servidor decide quem está na frente. Os dados são fictícios e não existe dinheiro real.

> **Estado atual: em construção.** O esqueleto, o modelo de dados e o pipeline de casos de uso estão prontos e testados. Os casos de uso (sessão, leilão, lance), a API e o tempo real ainda não existem. A seção [Roadmap](#roadmap) diz o que falta.

## O nome

Em japonês, 金 (dinheiro) e 鐘 (sino) se escrevem diferente e se leem igual: *kane*. Um leilão é isso, dinheiro e um sino que marca o fim. *Kyōbai* (競売) é a palavra para leilão.

## Problema e solução

**Problema.** Quando dois lances chegam no mesmo milissegundo, alguém precisa ganhar, e o saldo de quem perdeu não pode ficar preso nem negativo. É um problema pequeno de enunciar e fácil de errar: corrida entre requisições, reserva de crédito, repetição de requisição pela rede, fim do leilão decidido pelo relógio do cliente.

**Solução.** Um backend .NET em que o banco é a fonte da verdade da concorrência (índice único e `RowVersion`), cada lance é idempotente, o saldo líder fica reservado e é devolvido quando outro cobre, e o fim do leilão é decidido pelo relógio do servidor. Um bot simula participantes para a demonstração nunca ficar parada.

Não há seção de resultado: sem medição real, ela não existe. Quando houver teste de carga, o número entra aqui.

## Regras de negócio

- **Sessão anônima.** Um clique cria um participante com nome gerado e um JWT curto. Sem e-mail, sem senha, sem dado pessoal.
- **Créditos fictícios.** Cada sessão começa com um saldo fixo. A sessão expira em cerca de 24 horas, e o Worker a apaga quando nada mais aponta para ela (ver Trade-offs).
- **Saldo reservado.** Enquanto um participante lidera, o valor fica reservado. Um mesmo saldo só lidera um leilão por vez, então não "vence" dois leilões simultâneos que só poderia pagar uma vez.
- **Lance automático.** Um lance pode levar um teto: o sistema cobre os lances rivais em nome de quem o deu, só o necessário, até esse teto. O que fica reservado é o teto; no encerramento o vencedor paga o preço final e a sobra volta ao saldo. Um lance rival que não passa do teto é coberto na hora (a resposta avisa).
- **Anti-sniping, por leilão.** Lance nos últimos N segundos empurra o fim em M segundos (30 e 30 por padrão; 0 e 0 desliga). As prorrogações têm teto (10 por padrão, até 100): depois dele o lance continua valendo, mas o fim não anda mais, então lances contínuos não seguram o leilão aberto para sempre. Só o criador do leilão define N, M e o teto.
- **Perguntas ao vendedor.** Qualquer participante, menos o criador, faz uma pergunta pública num leilão aberto, e só o criador responde, uma vez. Quem tem 3 perguntas sem resposta espera, para uma sessão não encher a tela do vendedor. Perguntas e respostas chegam à tela ao vivo; os bots respondem às perguntas dos leilões deles pelo mesmo caso de uso.
- **Cargos.** A sessão carrega um cargo (`participant`; o Worker e o bot usam `system`). Os casos de uso exigem cargos, não uma permissão por ação.
- **Relógio do servidor.** O cliente só mostra a contagem; quem encerra é o servidor.

## Stack

.NET 10, ASP.NET, EF Core 10 (code first) e SQL Server. Mediator (gerado por source generator), FluentValidation e Mapperly. Testes com xUnit v3 e, para os de banco, SQL Server real em contêiner (Testcontainers). Front-end em repositório à parte.

## Arquitetura

Vertical Slice com focused services. As camadas só dependem das de baixo:

```
Common  ->  Database  ->  Service  ->  Infrastructure  ->  Api | Worker
```

| Projeto | Papel |
|---|---|
| `Kane.Common` | Kernel sem referências: enums, constantes (como os cargos) e helpers puros. |
| `Kane.Database` | `DbContext`, entidades, configurações e migrations. Não decide regra, só descreve como os dados são guardados. |
| `Kane.Service` | Onde mora a regra. Uma pasta em `Features/` é um caso de uso, com `Command`, `Handler`, `Response`, `Validator` e `Mapper`. |
| `Kane.Infrastructure` | Implementação das portas que o núcleo declara (SDKs e serviços externos). |
| `Kane.Api` / `Kane.Worker` | Os hosts: HTTP e SignalR, e o processo de fundo (bot, limpeza de sessões expiradas). |

### O pipeline de um caso de uso

Todo Command e Query passa pelos mesmos behaviors, nesta ordem (o primeiro é o mais externo):

| # | Behavior | O que garante |
|---|---|---|
| 1 | `NestedRequestGuard` | Um handler nunca chama outro handler. A lógica comum vira um service. |
| 2 | `Authorization` | Sem cargo não se gasta nada. Todo request declara `[RequireRole]` ou `[AnonymousAccess]`; sem nenhum dos dois, é negado. |
| 3 | `Validation` | Request inválido não abre transação. Responde 400 com os erros por campo. |
| 4 | `InMemoryIdempotent` | Primeiro nível, na memória do processo por cerca de um minuto. Duplicata que chega enquanto o primeiro roda recebe 409; a que chega depois recebe a mesma resposta. Não usa conexão. |
| 5 | `Transaction` | Command abre uma transação, o handler roda, há um único `SaveChanges` e o commit. Violação de índice único ou corrida perdida no `RowVersion` vira 409. |
| 6 | `DatabaseIdempotent` | Segundo nível, dentro da transação. A chave e a resposta são gravadas no mesmo commit do efeito, então o rollback desfaz a chave também. Dura cerca de 8 dias e sobrevive a reinício. |

A ordem é mecanismo, não preferência: trocar duas linhas desliga uma garantia. Por isso cada behavior tem teste próprio.

## Trade-offs

**SQL Server em vez de PostgreSQL.** Ganha: é o banco que a base de padrões da Mirai Code usa, e os testes rodam contra ele de verdade. Perde: Postgres é gratuito em qualquer hospedagem e mais comum em demos públicas. Faria sentido migrar se a hospedagem pública pesar no custo.

**Mediator por source generator em vez de MediatR.** Ganha: sem reflexão em tempo de execução, handler que falta vira erro de compilação, e não há licença comercial para controlar. Perde: o ecossistema e os exemplos do MediatR são bem maiores.

**Autorização no pipeline, negando por padrão.** O atributo fica no Command/Query e o behavior confere, então o caso de uso é protegido em qualquer host (a API e o bot do Worker). Ganha: esquecer o atributo falha alto em vez de abrir o caso de uso. Perde: toda request, até as públicas, precisa de uma declaração. A alternativa, um filter do ASP.NET, é mais simples, mas só protege HTTP.

**Cargos em vez de uma permissão por ação.** O token carrega um cargo (`participant`, `system`) e o caso de uso lista os cargos aceitos (`[RequireRole(Roles.Participant)]`). Ganha: o catálogo continua pequeno conforme os casos de uso crescem, e quem pode o quê se lê direto nos atributos. Perde: um cargo é grosso; "só o criador" é regra sobre o dado, então fica no handler. Permissões por ação fariam sentido quando os cargos precisassem de exceções finas.

**Saldo reservado em vez de conferir só no encerramento.** Ganha: um saldo não lidera vários leilões que só poderia pagar uma vez. Perde: mais escritas por lance (reservar o novo líder, liberar o antigo), todas na mesma transação. Conferir só no fim é mais simples, mas deixa um saldo "vencer" duas vezes.

**Reservar o teto, não o preço atual, no lance automático.** Ganha: o sistema pode subir o lance do líder sem nova checagem de saldo, então nunca promete dinheiro que o participante já gastou em outro lugar. Perde: o saldo parece menor que o devido até o encerramento (a sobra é liberada então). Reservar só o preço atual liberaria mais saldo, mas uma subida automática poderia falhar por falta de fundos no meio da disputa.

**Reler a lista de leilões em vez de empurrá-la.** A lista se atualiza a cada 4 segundos (pausa com a aba escondida), e a aba Abertos esconde na hora o que já passou do fim. Ganha: nenhuma sala a mais no hub e nenhum evento novo de "leilão criado". Perde: até 4 segundos para um leilão novo aparecer, e uma requisição por aba. Um grupo de lobby no SignalR seria instantâneo, mas exige eventos que o sistema não publica hoje.

**Reler a lista de leilões em vez de empurrá-la.** A lista se atualiza a cada 4 segundos (pausa com a aba escondida), e a aba Abertos esconde na hora o que já passou do fim. Ganha: nenhuma sala a mais no hub e nenhum evento novo de "leilão criado". Perde: até 4 segundos para um leilão novo aparecer, e uma requisição por aba. Um grupo de lobby no SignalR seria instantâneo, mas exige eventos que o sistema não publica hoje.

**Outbox com dispatcher em vez de publicar logo depois do commit.** O caso de uso grava o evento na mesma transação da mudança, e um dispatcher no Api lê a tabela e empurra por SignalR. Ganha: nenhum evento perdido ou fantasma se o processo cair entre o commit e a publicação, e os eventos gravados pelo Worker (leilão encerrado) chegam ao navegador sem ligação entre os dois processos. Perde: cerca de 250 ms de atraso por causa do polling, e pressupõe uma única instância do Api; com várias, cada uma só alcança os próprios clientes, e o caminho é um backplane (Redis ou Azure SignalR) mais a reivindicação das mensagens no banco. Publicar em memória depois do commit é mais simples, mas só vale para eventos que o próprio Api causou.

**Bots são participantes de verdade e passam pelos mesmos casos de uso.** O Worker mantém alguns bots (chamados "Bot ...", para ninguém confundir com pessoas) que criam leilões e dão lances, então quem chega sozinho encontra uma casa de leilões viva. Uma `BotStrategy` pura decide o que fazer; o Worker executa cada jogada pelos mesmos casos de uso `Create` e `Place`, como um participante (`ActAs`). Ganha: o bot nunca fura uma regra que uma pessoa respeita (leilão próprio, saldo, lance mínimo), e a demonstração exercita o caminho real, inclusive a concorrência. Perde: o bot gera carga e linhas, por isso tem expurgo de extrato e recarga próprios. Um bot que escrevesse direto nas tabelas seria mais simples e barato, mas não provaria nada.

**A limpeza segue as referências, em ordem.** Leilão encerrado sai depois de um dia (os lances vão junto); sessão vencida só sai quando nenhum lance, leilão ou liderança aponta para ela; bot nunca sai. O extrato de créditos mantém as linhas quando um leilão é apagado (o vínculo vira nulo), então o saldo continua se explicando pelo extrato. Apagar a sessão vencida de uma vez exigiria apagar em cascata o extrato de outros participantes ou quebrar o histórico de um leilão.

**Ids gerados no código (base `Entity`), com `ValueGeneratedNever`.** Toda entidade recebe um Guid sequencial quando é instanciada, então o handler pode usar `bid.Id` num evento ou token antes de qualquer gravação. O modelo também avisa o EF Core de que o banco nunca gera a chave. Sem isso, o EF presume que uma entidade com a chave já preenchida, adicionada pela navegação de um pai rastreado, é uma linha existente, e emite UPDATE em vez de INSERT; o sintoma foi um falso 409. Ganha: o Id é conhecido na hora, é testável sem banco, e o palpite INSERT/UPDATE some. Perde: a classe precisa herdar de `Entity` (um teste de arquitetura confere), e chaves derivadas dos dados, como as de idempotência, ficam de fora. Deixar o EF gerar o Id no `Add` (`SequentialGuidValueGenerator`) não exige classe base, mas o Id só existe depois do `Add`.

**Chave de idempotência derivada dos dados, não gerada pelo cliente.** No lance, a chave é um hash de (participante, leilão, valor), montado na borda da API. Ganha: a retentativa sempre gera a mesma chave sem o cliente guardar nada, e a chave nunca depende de relógio, porque a retentativa acontece em outro horário. Uma retentativa atrasada (depois de o participante já ter sido coberto) devolve a resposta original em vez de um 409 confuso. Perde: não distingue repetição deliberada de retentativa, o que aqui não importa, pois dois lances iguais nunca são válidos. Uma chave gerada uma vez pelo cliente (cabeçalho `Idempotency-Key`) é a escolha certa quando os mesmos dados podem acontecer duas vezes de verdade, como pagar o mesmo valor à mesma pessoa.

**Por que polling e não um aviso do banco ou do Worker?** As alternativas são uma notificação do SQL Server (Service Broker ou `SqlDependency`), o Worker chamando o Api por HTTP logo depois de gravar, ou um broker de mensagens (RabbitMQ, Azure Service Bus). Todas dão latência quase zero, mas cada uma traz uma peça a mais: prende o código a um recurso do banco, acopla os dois processos ou exige infraestrutura para manter. Consultar um índice filtrado pequeno a cada 250 ms custa quase nada, sobrevive ao reinício de qualquer um dos processos (o evento está na tabela) e 250 ms é imperceptível num leilão. Vale rever quando houver várias instâncias do Api, em que um broker ou um backplane será necessário de qualquer forma.

**Sessão anônima em vez de cadastro.** Ganha: nenhum dado pessoal, nada de LGPD, e o demo começa em um clique. Perde: não há histórico entre visitas. Cadastro opcional fica como evolução possível.

**Concorrência otimista em vez de lock.** `RowVersion` no leilão e índice único em `(AuctionId, Amount)`. Ganha: sem bloqueio e sem deadlock com muitos lances. Perde: quem perde a corrida precisa tentar de novo. Para um leilão, em que só um lance pode ser o maior, é o comportamento certo.

## Como rodar

Pré-requisito: .NET SDK 10.

```bash
dotnet build Kane.slnx
dotnet test --solution Kane.slnx      # runner Microsoft.Testing.Platform, configurado no global.json
dotnet run --project src/Kane.Api     # GET /health responde 200; documentação da API (Scalar) em /docs em Development, ou com Docs:Enabled=true
```

Para rodar os casos de uso é preciso um SQL Server. O `compose.yaml` sobe um local (runtime de contêiner: Docker ou Podman):

```bash
docker compose up -d        # ou: podman compose up -d
dotnet ef database update --project src/Kane.Database
curl -X POST http://localhost:5000/api/sessions   # 201 com a sessão anônima e o token
```

Os dados fictícios da demo vêm dos bots do Worker, que abrem leilões e dão lances. Os testes de integração sobem o próprio SQL Server via Testcontainers.

### A pilha inteira em contêineres

O `compose.full.yaml` sobe o SQL Server, a migração (bundle do EF, roda uma vez), a Api, o Worker com os bots e o front atrás de um nginx. Só o
front é publicado; a Api e o banco ficam na rede interna. Os dois segredos não têm valor padrão de propósito:

```bash
cp .env.example .env     # preencha SQL_PASSWORD e JWT_SIGNING_KEY (openssl rand -base64 48)
docker compose -f compose.full.yaml up --build   # http://localhost:8080
```

Os repositórios `kane-web` e `mirai-code-ui` precisam ficar ao lado deste (ou apontados por `KANE_WEB_DIR` e `MIRAI_UI_DIR`); o pacote de UI
privado é construído do fonte, nunca publicado. Construir a imagem do front exige Docker com BuildKit (o socket do Podman não tem contextos de
build nomeados).

### Imagens publicadas

Todo push na `main` que passa nos testes e na varredura do Trivy publica três imagens públicas no GitHub Container Registry, sem precisar compilar nada:

```bash
podman pull ghcr.io/mirai-code-dev/kane-api:latest      # também kane-worker e kane-migrate
```

Tags: `latest`, o SHA curto do commit e `X.Y.Z` para uma tag `vX.Y.Z`. As imagens não levam segredo: precisam de um SQL Server (`ConnectionStrings__Kane`) e, na Api, de `Jwt__SigningKey`, do mesmo jeito que o `compose.full.yaml` passa. Rode `kane-migrate --connection "<connection string>"` uma vez antes da Api.

O que conferir antes de expor:

- **Chave de assinatura.** `Jwt:SigningKey` é obrigatória fora do Development e precisa ter 32 bytes ou mais; quem a tem emite sessões. Vem do
  ambiente, nunca de arquivo versionado.
- **Proxy e IP real.** O limite de requisições é por IP, então a Api só confia no `X-Forwarded-For` vindo das redes de
  `ForwardedHeaders:KnownNetworks`. Sem a lista, o cabeçalho é ignorado. O compose lista as redes do Docker (`172.16.0.0/12`) e do Podman
  (`10.0.0.0/8`); se a sua usar outra faixa, todo visitante parece o túnel e todos dividem um só limite.
- **Entrada limitada.** Preço, incremento e lance têm teto em `Creditos.ValorMaximo` (1 bilhão), então a aritmética do leilão não estoura. No
  hub, a conexão só entra em leilão que existe e em no máximo 10 salas.
- **Token na URL.** O SignalR manda o token em `?access_token`. O nginx do `kane-web` registra só o caminho, e o log de erro fica restrito a
  falhas críticas. Qualquer outro proxy ou CDN na frente precisa fazer o mesmo.
- **TLS.** O compose fala HTTP puro; o TLS é da borda (Caddy, balanceador, Cloudflare). Atrás dela o `X-Forwarded-Proto` já passa.
- **CORS.** Desligado por padrão. Com o front em outra origem (Cloudflare Pages), liste-a em `Cors:AllowedOrigins` (no compose: `CORS_ORIGIN`). Não
  há credenciais, porque o token vai em header ou na query, e o `Date` é exposto porque o front o usa para acertar o relógio do leilão.
- **Docs.** O Scalar fica desligado fora do Development, salvo `Docs:Enabled=true`.
- **Um Worker só.** O encerramento dos leilões e os bots pressupõem uma única instância do Worker.

### Demo público (front no Cloudflare Pages, Api atrás de um túnel)

O front é estático e fica sempre no ar, então consegue avisar quando o back está desligado (veja o README do `kane-web`). A Api, o Worker e o SQL Server rodam em qualquer máquina com Docker, alcançados por um Cloudflare Tunnel: nenhuma porta aberta, e o TLS fica no Cloudflare.

1. No Cloudflare Zero Trust, crie um túnel, copie o token e adicione um hostname público (por exemplo `kane-api.<seu domínio>`) apontando para `http://api:8080`.
2. No `.env`: `TUNNEL_TOKEN` e `CORS_ORIGIN` (a origem do front, por exemplo `https://kane.<seu domínio>`).
3. `docker compose -f compose.full.yaml --profile tunnel up -d sqlserver migrate api worker tunnel` (sem o `web`: o front mora no Pages).
4. Construa o front com `VITE_API_URL=https://kane-api.<seu domínio>`.

Para desligar o demo, `docker compose -f compose.full.yaml --profile tunnel down`; o front passa a mostrar a página offline.

No Windows, `./demo.ps1` é um atalho: `rebuild` (padrão, reconstrói `migrate`, `api` e `worker` e sobe a pilha), `up`, `down`, `logs` e `status`.

### Verificações de segurança

O `.github/workflows/seguranca.yml` roda a cada push, pull request e toda semana (CVE novo aparece sem mudança de código): pacotes NuGet vulneráveis (inclusive transitivos), SAST com Semgrep (regras do OWASP Top 10 e de C#), Trivy para dependências, segredos e má configuração do Dockerfile, Trivy nas três imagens (CVEs de SO e runtime) e gitleaks sobre todo o histórico. As ferramentas rodam como imagens de contêiner fixadas por digest, e toda action é fixada por SHA de commit. O Dependabot (com cooldown de 7 dias) mantém NuGet, actions e imagens base em dia. O CodeQL ficou de fora de propósito: exige plano pago enquanto o repositório for privado.

## Roadmap

- [x] Esqueleto em camadas, entidades e migration inicial
- [x] Pipeline do Mediator com testes
- [x] Sessão anônima (participante, saldo inicial, JWT)
- [x] Criar leilão e dar lance (saldo reservado, anti-sniping, concorrência otimista)
- [x] Encerrar leilão (Worker) e buscar com paginação
- [x] Outbox transacional e SignalR para o tempo real (novo lance, lance coberto, leilão encerrado)
- [x] Idempotência em dois níveis (chave derivada dos dados) e expurgo de chaves e eventos antigos
- [x] Bot e limpeza de sessões vencidas e leilões antigos no Worker
- [x] Dados do item (categoria, condição), lance automático e quem está vendo
- [ ] Testes de concorrência com SQL Server real e testes de arquitetura
- [x] Front-end (repositório à parte): lista e leilão ao vivo, lance automático, curva de lances, perguntas ao vendedor e página "como funciona"
- [x] Contêineres para a pilha inteira (`compose.full.yaml`) e CI
- [ ] Hospedagem pública

Feito por [Mirai Code](https://miraicode.dev).

## Licença

Todos os direitos reservados. O código é público para leitura e avaliação; não é licenciado para reutilização ou redistribuição.
