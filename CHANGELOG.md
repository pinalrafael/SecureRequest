# Changelog

Alterações relevantes do SecureRequest serão registradas neste arquivo.

## Unreleased

### Arquitetura e protocolo

- Definição da organização do repositório com `src/`, `tests/`, `examples/` e `docs/`.
- Remoção conceitual da pasta `implementations`; cada implementação pertence diretamente a `src/`.
- Definição do envelope com componentes identificados por nome.
- Definição da identificação do algoritmo exclusivamente pela configuração local, sem campo de algoritmo no payload ou envelope.
- Definição do payload com versão, `requestId`, `keyId`, `createdAt`, `data` e metadados opcionais.
- Definição da API .NET centralizada em um único `SecureRequestProcessor` e um único `SecureRequestOptions`.
- Definição das operações genéricas `EncryptAsync` e `DecryptAsync`.
- Definição do contrato de algoritmos personalizados por meio de `ISecureRequestAlgorithm`.
- Definição do contrato de proteção contra replay por meio de `IReplayProtectionStore`.
- AES-256-GCM definido como perfil padrão da implementação inicial.
- Definição das regras de validade, rotação e identificação de chaves.
- Definição das regras de consumo atômico de identificadores de requisição.
- Otimização da estrutura interna de expiração do armazenamento em memória utilizando `PriorityQueue`.
- Definição da remoção ordenada de entradas expiradas, sem necessidade de percorrer todo o dicionário a cada requisição.

### Implementação .NET

- Implementação do processador central `SecureRequestProcessor`.
- Implementação da criptografia e descriptografia utilizando AES-256-GCM.
- Implementação da serialização e desserialização de envelopes.
- Implementação da codificação Base64 externa e Base64URL dos componentes.
- Implementação da construção de dados autenticados adicionais (AAD).
- Implementação da seleção e validação de chaves.
- Implementação do snapshot das opções e cópia do material criptográfico durante a inicialização do processador.
- Implementação da serialização e validação dos payloads.
- Implementação da validação de versão e timestamp.
- Implementação da proteção contra replay com `InMemoryReplayProtectionStore`.
- Otimização do `InMemoryReplayProtectionStore` com `Dictionary<Guid, DateTimeOffset>` para consulta de identificadores e `PriorityQueue<Guid, DateTimeOffset>` para controle de expiração.
- Manutenção do consumo atômico de identificadores por meio de sincronização.
- Implementação da possibilidade de injetar armazenamento externo por meio de `IReplayProtectionStore`.
- Implementação do suporte a provedores criptográficos personalizados.
- Definição dos resultados e códigos de erro por meio de `SecureRequestResult<TData>` e `SecureRequestErrorCode`.
- Implementação de validação dos componentes AES-GCM, incluindo quantidade, nomes e tamanhos esperados.
- Implementação de limpeza dos buffers temporários de criptografia em caso de falha.
- Implementação de limpeza do buffer de plaintext quando a descriptografia ou autenticação falha.
- Preservação do contrato de componentes `ct`, `iv` e `tag`.
- Utilização de nonce aleatório de 96 bits e tag de autenticação de 128 bits no perfil AES-256-GCM.
- Ampliação dos testes automatizados para cenários de expiração, ordenação diferente entre inserção e vencimento e remoção de múltiplas entradas expiradas.

### Testes automatizados

- Ampliação da cobertura de testes da implementação AES-256-GCM.
- Inclusão de testes de criptografia e descriptografia com preservação do conteúdo original.
- Validação dos nomes e tamanhos dos componentes criptográficos.
- Verificação da geração de nonces distintos em operações independentes.
- Testes de integridade para ciphertext, nonce, tag e Associated Authenticated Data (AAD).
- Testes de rejeição de chaves, componentes e parâmetros inválidos.
- Testes de cancelamento das operações criptográficas.
- Testes com payloads vazios, binários e de 1 MB.
- Testes de concorrência com operações simultâneas de criptografia e descriptografia.
- Validação do isolamento entre mensagens e contextos de AAD em operações concorrentes.
- Validação da implementação em configurações Debug e Release.

Resultado da suíte automatizada .NET:

| Configuração | Total | Aprovados | Falhas | Ignorados |
|---|---:|---:|---:|---:|
| Debug | 227 | 227 | 0 | 0 |
| Release | 227 | 227 | 0 | 0 |

Compilação isolada da biblioteca em Release concluída com sucesso.

Os resultados representam as execuções realizadas no ambiente de desenvolvimento e não substituem testes de carga, análise criptográfica ou auditoria independente.

### Benchmarks

- Inclusão de benchmarks para comparar a remoção de entradas expiradas utilizando uma implementação baseada em `Dictionary`, uma implementação baseada em `PriorityQueue` e a classe de produção `InMemoryReplayProtectionStore`.
- Avaliação com conjuntos de 1.000, 10.000 e 50.000 entradas.
- Comparação de alocações de memória durante a execução dos cenários.

Resultados registrados:

| Entradas | Dictionary (ms) | PriorityQueue (ms) | Produção (ms) |
|---:|---:|---:|---:|
| 1.000 | 0,0502 | 0,0026 | 0,0034 |
| 10.000 | 0,1505 | 0,0039 | 0,0032 |
| 50.000 | 0,5483 | 0,0045 | 0,0032 |

Alocações registradas:

| Implementação | Alocação |
|---|---:|
| Dictionary | 360 bytes |
| PriorityQueue | 40 bytes |
| Produção | 40 bytes |

Os resultados representam os cenários sequenciais avaliados e não devem ser interpretados como garantias de throughput ou desempenho sob carga concorrente.

### Documentação

- Atualização da documentação geral e dos guias .NET.
- Inclusão da documentação do exemplo Console .NET.
- Atualização da visão da arquitetura e do modelo de segurança.
- Inclusão da documentação de ciclo de vida e Dependency Injection.
- Inclusão da documentação de referência da API .NET.
- Inclusão da documentação específica do formato do payload.
- Revisão da especificação v1.
- Atualização da documentação de criptografia, envelope e gerenciamento de chaves.
- Atualização da documentação de proteção contra replay, incluindo a estrutura de expiração baseada em `PriorityQueue`.
- Atualização do catálogo de códigos de erro.
- Detalhamento do perfil AES-256-GCM, incluindo parâmetros criptográficos, componentes, nonce, AAD e processos de criptografia e descriptografia.
- Documentação das recomendações de concorrência, proteção de buffers e tratamento de falhas criptográficas.
- Inclusão de orientações sobre testes criptográficos e interoperabilidade.
- Alinhamento dos documentos com a arquitetura atual da implementação .NET.
- Registro dos resultados dos benchmarks e das limitações da implementação em memória.

### Pendente

- Revisão integral e finalização da implementação .NET.
- Ampliação contínua da suíte de testes de segurança e casos extremos.
- Implementação e validação de armazenamento distribuído para replay.
- Publicação de vetores criptográficos de referência.
- Congelamento formal da especificação interoperável v1.
- Validação final da API Reference com os arquivos-fonte públicos.
- Implementações Java, Objective-C, PHP e JavaScript.
- Testes de interoperabilidade entre linguagens.
- Avaliação da proteção de respostas HTTP.
- Testes de carga e concorrência em cenários representativos de produção.
- Revisão independente de segurança antes de uso em produção.