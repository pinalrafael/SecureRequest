# SecureRequest

Biblioteca e protocolo multiplataforma para proteger o conteúdo de requisições e, futuramente, respostas HTTP por meio de criptografia autenticada, validação temporal e proteção contra replay.

O projeto pretende oferecer implementações interoperáveis em **.NET, Java, Objective-C, PHP e JavaScript**, mantendo um contrato de protocolo comum e APIs idiomáticas em cada plataforma.

> **Status:** desenvolvimento ativo. A implementação .NET já possui uma estrutura funcional de criptografia, processamento de envelopes, validação de payloads e proteção contra replay, com testes automatizados. As demais linguagens e algumas áreas da especificação interoperável ainda estão planejadas ou em desenvolvimento.
>
> Não utilize em produção sem revisão independente de segurança e validação de interoperabilidade.

## Objetivos

- Proteger o conteúdo de mensagens transmitidas por aplicações.
- Detectar adulteração por autenticação criptográfica.
- Validar timestamps e validade das mensagens.
- Detectar reutilização de identificadores de requisição.
- Suportar múltiplas chaves, identificação de chave e rotação.
- Permitir provedores criptográficos personalizados.
- Manter interoperabilidade entre as linguagens suportadas.
- Não depender de um framework HTTP específico no núcleo da biblioteca.
- Permitir a evolução futura para proteção de respostas HTTP.

**HTTPS continua obrigatório.** SecureRequest complementa TLS; não o substitui e não fornece, por si só, autenticação de usuário ou autorização de operações.

## Estrutura do repositório

```text
SecureRequest/
├── docs/
│   ├── architecture/
│   ├── getting-started/
│   └── protocol/
├── src/
│   └── dotnet/
│       └── SecureRequest/
│           ├── SecureRequest/
│           └── SecureRequest.Tests/
├── tests/                  # Testes adicionais e interoperabilidade
├── examples/
│   └── dotnet/
│       └── SecureRequest.Example/
├── README.md
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE
└── SECURITY.md
```

As implementações ficam organizadas diretamente em `src/`, sem uma pasta intermediária `implementations`.

Os testes específicos da implementação .NET ficam junto à estrutura correspondente em `src/dotnet/SecureRequest/`. A pasta `tests/` é destinada à organização de testes adicionais, incluindo segurança e interoperabilidade entre linguagens.

## Estado do projeto

### Arquitetura e protocolo

- [x] Definição inicial do envelope com componentes identificados por nome.
- [x] Decisão de manter a identificação do algoritmo na configuração local, não no payload ou envelope.
- [x] Definição inicial do payload e dos campos de controle.
- [x] Definição de um processador central `SecureRequestProcessor`.
- [x] Definição de uma única classe de configuração `SecureRequestOptions`.
- [x] Definição das operações genéricas `EncryptAsync` e `DecryptAsync`.
- [x] Definição do contrato de algoritmo personalizado `ISecureRequestAlgorithm`.
- [x] Definição do contrato de proteção contra replay `IReplayProtectionStore`.
- [x] Documentação inicial de gerenciamento de chaves, erros e proteção contra replay.

### Implementação .NET

- [x] Estrutura inicial da biblioteca .NET 10.
- [x] Processador central para criptografia e descriptografia.
- [x] Perfil AES-256-GCM.
- [x] Serialização e parsing do envelope.
- [x] Codificação Base64 e Base64URL.
- [x] Construção de dados autenticados adicionais (AAD).
- [x] Seleção de chaves e validação de validade.
- [x] Serialização e validação do payload.
- [x] Validação temporal das mensagens.
- [x] Proteção contra replay com armazenamento em memória.
- [x] Suporte ao fornecimento de algoritmos personalizados.
- [x] Suporte à injeção de armazenamento externo para replay.
- [x] Snapshot da configuração e cópia do material criptográfico durante a inicialização do processador.
- [x] Testes automatizados para os principais componentes e fluxos.

<badge color="success">118 testes aprovados</badge>

Último resultado registrado: 118 testes executados, 0 falhas e 0 testes ignorados.

### Próximas etapas

- [ ] Revisar integralmente a implementação .NET.
- [ ] Ampliar os testes de segurança e casos extremos.
- [ ] Implementar e validar armazenamento distribuído para replay.
- [ ] Definir e publicar vetores criptográficos de referência.
- [ ] Finalizar e congelar formalmente a especificação interoperável v1.
- [ ] Validar os contratos públicos e a API Reference .NET.
- [ ] Implementar Java.
- [ ] Implementar Objective-C.
- [ ] Implementar PHP.
- [ ] Implementar JavaScript.
- [ ] Executar testes cruzados entre todas as linguagens.
- [ ] Avaliar a proteção de respostas HTTP.
- [ ] Realizar revisão independente de segurança antes de uso em produção.

## Documentação

### Arquitetura e segurança

- [Visão da arquitetura](docs/architecture/overview.md)
- [Modelo de segurança](docs/architecture/security-model.md)
- [Ciclo de vida e Dependency Injection](docs/architecture/lifecycle-and-dependency-injection.md)
- [API Reference .NET](docs/architecture/dotnet-api-reference.md)
- [Política de segurança](SECURITY.md)

### Protocolo

- [Especificação v1](docs/protocol/specification-v1.md)
- [Formato do envelope](docs/protocol/envelope-format.md)
- [Formato do payload](docs/protocol/payload-format.md)
- [Criptografia](docs/protocol/encryption.md)
- [Gerenciamento de chaves](docs/protocol/key-management.md)
- [Proteção contra replay](docs/protocol/replay-protection.md)
- [Códigos de erro](docs/protocol/error-codes.md)

### Guias e exemplos

- [Início rápido .NET](docs/getting-started/dotnet.md)
- [Exemplo Console .NET](examples/dotnet/README.md)

Os guias das demais linguagens estão organizados em `docs/getting-started/` e serão preenchidos conforme suas implementações forem desenvolvidas.

## Conceitos importantes

- **Seleção do algoritmo:** feita exclusivamente pela configuração local. O algoritmo não é anunciado nem negociado pelo envelope.
- **Envelope:** utiliza componentes identificados por nome, como `ct`, `iv` e `tag` no perfil AES-GCM.
- **Identificação da chave:** o `keyId` identifica a chave selecionada e não é um segredo.
- **Payload:** contém versão, `requestId`, `keyId`, `createdAt`, `data` e metadados opcionais.
- **Proteção contra replay:** utiliza consumo atômico do `requestId`. O armazenamento em memória protege apenas dentro de uma instância do processo.
- **Armazenamento distribuído:** necessário quando várias instâncias precisam compartilhar a proteção contra replay.
- **Metadados:** informações fornecidas pelo cliente são dados não confiáveis e não comprovam a identidade do dispositivo.
- **Autenticação e autorização:** continuam sendo responsabilidades da aplicação integradora.
- **Transporte:** HTTPS continua obrigatório.

Consulte a [especificação do protocolo](docs/protocol/specification-v1.md) antes de criar uma implementação em outra linguagem.