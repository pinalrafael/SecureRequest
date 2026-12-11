
# SecureRequest

Biblioteca e protocolo multiplataforma para proteger o conteúdo de requisições e, futuramente, respostas HTTP por meio de criptografia autenticada, validação temporal e proteção contra replay.

O projeto pretende oferecer implementações interoperáveis em **.NET, Java, Objective-C, PHP e JavaScript**, mantendo um contrato de protocolo comum e APIs idiomáticas em cada plataforma.

> **Status:** desenvolvimento ativo. A implementação .NET está em desenvolvimento. As demais linguagens e algumas áreas do protocolo ainda estão planejadas ou em especificação. Não utilize em produção sem revisão de segurança e validação de interoperabilidade.

## Objetivos

- Proteger o conteúdo de mensagens transmitidas por aplicações.
- Detectar adulteração por autenticação criptográfica.
- Validar timestamps e validade das mensagens.
- Detectar reutilização de identificadores de requisição.
- Suportar múltiplas chaves, identificação de chave e rotação.
- Permitir provedores criptográficos personalizados.
- Manter interoperabilidade entre as linguagens suportadas.
- Não depender de um framework HTTP específico no núcleo da biblioteca.

**HTTPS continua obrigatório.** SecureRequest complementa TLS; não o substitui e não fornece, por si só, autenticação de usuário ou autorização de operações.

## Estrutura do repositório

```text
SecureRequest/
├── docs/                   # Protocolo, arquitetura e guias
├── src/                    # Código-fonte das bibliotecas por linguagem
│   └── dotnet/
│       └── SecureRequest/
├── tests/                  # Testes por linguagem, segurança e interoperabilidade
├── examples/               # Aplicações demonstrativas por linguagem
│   └── dotnet/
│       └── SecureRequest.Example/
├── README.md
├── CHANGELOG.md
├── CONTRIBUTING.md
└── SECURITY.md
```

Não há uma pasta `implementations`: as implementações ficam organizadas diretamente em `src/`.

## Estado do projeto

- [x] Definição de envelope com componentes identificados por nome.
- [x] Decisão de manter a identificação do algoritmo na configuração local, não no payload.
- [x] Definição inicial do payload e dos campos de controle.
- [x] Definição da API .NET com um único `SecureRequestProcessor` e um único `SecureRequestOptions`.
- [x] Estrutura inicial de testes .NET.
- [x] Estrutura de documentação e exemplos por linguagem.
- [ ] Finalizar e revisar a implementação .NET.
- [ ] Executar e ampliar a suíte automatizada .NET.
- [ ] Implementar e validar armazenamento distribuído para replay.
- [ ] Publicar vetores criptográficos de referência.
- [ ] Implementar Java, Objective-C, PHP e JavaScript.
- [ ] Executar testes cruzados entre todas as linguagens.
- [ ] Revisão independente de segurança antes de uso em produção.

## Documentação

### Arquitetura e segurança
- [Visão da arquitetura](docs/architecture/overview.md)
- [Modelo de segurança](docs/architecture/security-model.md)
- [Política de segurança](SECURITY.md)

### Protocolo
- [Especificação v1](docs/protocol/specification-v1.md)
- [Formato do envelope](docs/protocol/envelope-format.md)
- [Criptografia](docs/protocol/encryption.md)
- [Gerenciamento de chaves](docs/protocol/key-management.md)
- [Proteção contra replay](docs/protocol/replay-protection.md)
- [Códigos de erro](docs/protocol/error-codes.md)

### Guias
- [Início rápido .NET](docs/getting-started/dotnet.md)
- [Exemplo .NET](examples/dotnet/README.md)
- Guias das demais linguagens: `docs/getting-started/`

## Conceitos importantes

- O algoritmo criptográfico é selecionado por configuração local. Não é anunciado nem negociado pelo envelope.
- O envelope utiliza componentes identificados por nome, como `ct`, `iv` e `tag` no perfil AES-GCM.
- O `keyId` identifica a chave selecionada; não é um segredo.
- O `requestId` é único por mensagem e permite proteção contra reutilização.
- A proteção contra replay depende de armazenamento atômico. Um armazenamento em memória serve apenas para cenários locais ou demonstrações.
- Metadados fornecidos pelo cliente são dados não confiáveis e não comprovam a identidade do dispositivo.

Consulte a [especificação do protocolo](docs/protocol/specification-v1.md) antes de criar uma implementação em outra linguagem.
