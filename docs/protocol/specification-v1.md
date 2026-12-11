# SecureRequest Protocol v1

**Status:** especificação de trabalho em desenvolvimento.

Antes de declarar interoperabilidade ou prontidão para produção, todos os detalhes normativos devem ser validados por vetores cruzados, testes de conformidade e revisão de segurança.

## 1. Convenções

O protocolo utiliza as seguintes convenções:

- Texto: UTF-8.
- Payload: JSON.
- Componentes binários: Base64URL sem padding.
- Codificação externa do envelope: Base64 padrão sobre o texto UTF-8.
- Identificador do formato do envelope: `SR1`.
- Algoritmo criptográfico: definido exclusivamente na configuração local das partes.
- Componentes do envelope: identificados por nome.
- Identificador da chave: `keyId`.

O algoritmo não é anunciado no payload nem no envelope. As partes devem utilizar configurações criptográficas compatíveis.

Não existe negociação automática de algoritmos ou fallback silencioso.

## 2. Payload

O payload representa os dados lógicos protegidos pelo SecureRequest.

Sua estrutura de referência é:

```json
{
  "version": 1,
  "requestId": "550e8400-e29b-41d4-a716-446655440000",
  "keyId": "KEY_2026_01",
  "createdAt": 1797000000,
  "data": {
    "action": "GetUsers"
  },
  "meta": {
    "platform": "Android",
    "device": "DeviceModel",
    "appVersion": "1.0.0"
  }
}
```

### 2.1. Campos

| Campo | Tipo | Obrigatório | Descrição |
|---|---|---|---|
| `version` | Integer | Sim | Versão do esquema do payload. |
| `requestId` | UUID | Sim | Identificador único da requisição. |
| `keyId` | String | Sim | Identificador da chave utilizada. |
| `createdAt` | Integer | Sim | Unix timestamp em segundos. |
| `data` | JSON | Sim | Dados específicos da aplicação. |
| `meta` | JSON ou null | Não | Metadados opcionais fornecidos pela aplicação. |

### 2.2. version

Identifica a versão do esquema do payload.

A versão inicial é `1`.

A versão do payload é independente da versão do envelope.

Versões não suportadas devem ser rejeitadas, sem interpretação automática como uma versão anterior.

### 2.3. requestId

Identifica unicamente uma requisição lógica.

É utilizado para:

- Proteção contra replay.
- Correlação de requisições.
- Rastreamento operacional.

Deve ser gerado um novo identificador para cada nova requisição lógica.

Quando a proteção contra replay estiver habilitada, o identificador deve ser consumido atomicamente pelo armazenamento configurado.

### 2.4. keyId

Identifica a chave criptográfica associada à requisição.

O campo é obrigatório no payload, mesmo quando o identificador externo da chave é omitido do envelope.

Quando o envelope contém um `keyId` externo, o identificador interno do payload deve corresponder à chave selecionada para descriptografia.

O identificador da chave não é secreto e não substitui autenticação.

### 2.5. createdAt

Representa o momento de criação da requisição em Unix timestamp, utilizando segundos.

O destinatário valida esse valor utilizando sua configuração local de tempo de vida e tolerância de relógio.

### 2.6. data

Contém os dados específicos da aplicação.

Pode representar qualquer estrutura JSON compatível com o contrato da aplicação destinatária.

A validação de tipos, autorização, conteúdo e regras de negócio permanece sob responsabilidade da aplicação.

### 2.7. meta

Contém metadados opcionais associados à requisição.

Pode ser utilizado para diagnóstico, compatibilidade, telemetria e rastreamento.

Os metadados são informações fornecidas pela aplicação cliente e não constituem prova de identidade, integridade ou legitimidade do dispositivo.

### 2.8. Serialização

O payload é serializado em JSON e convertido para UTF-8 antes da criptografia.

A implementação .NET inicial utiliza:

- Nomes de propriedades em camelCase.
- Correspondência de nomes sensível a maiúsculas e minúsculas.
- Preservação de valores null.
- Serialização sem indentação.

As implementações em outras linguagens devem preservar a estrutura lógica, os tipos e os valores do contrato.

A ordem das propriedades JSON não possui significado semântico no protocolo.

Não se deve introduzir canonicalização JSON implícita sem uma definição normativa específica.

## 3. Envelope

O envelope representa a estrutura externa utilizada para transportar os componentes criptográficos.

### 3.1. Formato lógico

```text
SR1|keyId|name=value|name=value|...
```

O identificador externo da chave pode ser omitido quando a configuração permitir a seleção inequívoca de uma única chave.

### 3.2. Perfil AES-GCM

Com identificador externo:

```text
SR1|KEY_2026_01|ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

Com chave única e identificador externo omitido:

```text
SR1||ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

O texto completo do envelope é codificado em UTF-8 e, em seguida, convertido para Base64 padrão para transporte.

### 3.3. Componentes nomeados

Os componentes são identificados por nomes.

Regras:

- A ordem dos componentes não é semanticamente significativa.
- Componentes duplicados são inválidos.
- Componentes desconhecidos são rejeitados.
- Os nomes devem utilizar `[A-Za-z0-9._-]+`.
- Os valores binários utilizam Base64URL sem padding.
- Os componentes obrigatórios dependem do algoritmo configurado.

No perfil AES-GCM:

| Componente | Conteúdo |
|---|---|
| `ct` | Ciphertext. |
| `iv` | Nonce. |
| `tag` | Tag de autenticação. |

### 3.4. Codificações

Existem duas etapas distintas de codificação:

1. Cada componente binário é convertido para Base64URL sem padding.
2. O texto UTF-8 completo do envelope é convertido para Base64 padrão.

As implementações devem respeitar ambas as etapas e não confundir Base64 padrão com Base64URL.

## 4. Seleção de algoritmo e chave

### 4.1. Algoritmo

- O algoritmo é configurado localmente nas duas partes.
- Não existe negociação de algoritmo.
- Não existe fallback automático.
- O algoritmo não é anunciado no payload ou envelope.
- As aplicações devem possuir configurações compatíveis.

### 4.2. Seleção de chave

O `keyId` externo funciona como seletor público da chave.

O destinatário não deve tentar vários algoritmos ou descriptografar sequencialmente com todas as chaves disponíveis.

Regras:

- Quando houver múltiplas chaves, o identificador externo é necessário para selecionar a chave.
- Quando o identificador externo for omitido, a configuração deve permitir seleção inequívoca da chave.
- A validade temporal da chave deve ser verificada.
- Após a descriptografia, o `keyId` interno deve corresponder à chave selecionada.
- Um identificador desconhecido deve resultar em rejeição.

O identificador externo não é um segredo e não constitui autenticação por si só.

## 5. Criptografia e autenticação

### 5.1. Perfil AES-256-GCM

AES-256-GCM é o perfil padrão inicial.

Parâmetros:

| Parâmetro | Tamanho |
|---|---:|
| Chave | 32 bytes |
| Nonce | 12 bytes |
| Tag | 16 bytes |

Esses são requisitos do algoritmo, não limites universais do protocolo.

Cada provedor deve validar os requisitos próprios do algoritmo implementado.

### 5.2. Nonce

O nonce GCM não pode ser reutilizado com a mesma chave.

A implementação inicial utiliza geração aleatória de nonce de 96 bits.

A geração aleatória reduz a probabilidade de colisão, mas não elimina a necessidade de uma política de utilização, limites operacionais e rotação de chaves.

### 5.3. Additional Authenticated Data (AAD)

Quando o perfil utiliza AAD, os campos externos definidos pelo protocolo são autenticados por uma representação canônica.

O AAD não é criptografado, mas qualquer alteração nos dados autenticados deve invalidar a autenticação.

A implementação .NET utiliza:

- Strings codificadas em UTF-8.
- Prefixos de tamanho com inteiros sem sinal de 32 bits em big-endian.
- Nomes de componentes ordenados ordinalmente.
- Representação determinística dos campos autenticados.

A construção deve vincular:

- Versão externa do envelope.
- Identificador externo da chave.
- Nomes dos componentes.

A representação canônica deve ser idêntica em todas as linguagens.

A definição normativa completa da sequência de campos, da contagem de componentes e dos bytes produzidos deve ser confirmada por vetores compartilhados antes do congelamento formal da especificação.

### 5.4. Provedores personalizados

Algoritmos personalizados devem declarar seus componentes e validar seus próprios parâmetros criptográficos.

Um provedor não é considerado compatível apenas por produzir um envelope sintaticamente válido.

Deve seguir o contrato de autenticação configurado, respeitar os requisitos de segurança do algoritmo e possuir vetores de teste reproduzíveis.

Algoritmos sem AAD nativo exigem um mecanismo externo de autenticação seguro, como HMAC com chave independente ou derivada adequadamente, ou um autenticador personalizado.

Não deve existir downgrade automático nem modo sem autenticação no perfil normal.

## 6. Validação de tempo

O payload contém `createdAt` em Unix timestamp de segundos.

O destinatário utiliza sua configuração local:

- `RequestLifetime`: tempo máximo de vida da requisição.
- `AllowedClockSkew`: tolerância para diferenças entre relógios.

A expiração é calculada localmente pelo destinatário.

O cliente não pode definir uma expiração que substitua a política configurada pelo destinatário.

Timestamps futuros além da tolerância permitida devem ser rejeitados.

Requisições expiradas devem ser rejeitadas.

## 7. Replay protection

A proteção contra replay utiliza o `requestId` presente no payload.

Após a autenticação e as validações necessárias da mensagem, o destinatário deve consumir o identificador atomicamente antes de executar a operação protegida.

Regras:

- Um identificador já consumido deve ser rejeitado.
- A operação de consumo deve ser atômica.
- A validade do registro deve ser compatível com a política temporal do destinatário.
- Em múltiplas instâncias, o armazenamento deve ser compartilhado.
- Falhas no armazenamento obrigatório não devem ser ignoradas silenciosamente.

### 7.1. Armazenamento em memória

A implementação .NET cria automaticamente um `InMemoryReplayProtectionStore` quando a proteção contra replay está habilitada e nenhum armazenamento externo é fornecido.

Esse armazenamento protege apenas dentro de sua própria instância e do processo atual.

Seu estado não é compartilhado entre processos e é perdido quando a aplicação é encerrada.

Para aplicações que utilizam esse armazenamento automático, recomenda-se compartilhar uma única instância de `SecureRequestProcessor`.

### 7.2. Ambientes distribuídos

Em aplicações distribuídas, todas as instâncias que aceitam as mesmas mensagens devem compartilhar um armazenamento com consumo atômico.

Podem ser utilizados mecanismos como Redis ou bancos de dados com restrições de unicidade e operações transacionais apropriadas.

A proteção contra replay não substitui idempotência ou autorização.

Também não impede que alguém que capturou uma mensagem válida consiga submetê-la antes do remetente legítimo.

## 8. Respostas

O envelope pode ser reutilizado para transportar conteúdo protegido em respostas.

O contrato completo de resposta, a correlação com a requisição original, o tratamento de erros e a política de retry ainda precisam de especificação própria.

Não se deve inferir um formato de resposta diferente do contrato já definido.

A utilização do mesmo formato de envelope não implica que todas as regras de processamento de requisições sejam automaticamente aplicáveis às respostas.

## 9. Limites operacionais

Limites de tamanho do envelope, quantidade de componentes e profundidade JSON podem ser configurados para proteger os recursos das aplicações.

Esses limites não definem tamanhos criptográficos universais.

Cada provedor deve validar os parâmetros e requisitos próprios do algoritmo implementado.

As aplicações devem considerar limites para:

- Tamanho total do envelope.
- Tamanho do payload descriptografado.
- Quantidade de componentes.
- Tamanho individual dos componentes.
- Profundidade e complexidade do JSON.

Os limites normativos e os respectivos comportamentos de rejeição ainda precisam ser definidos.

## 10. Segurança operacional

- HTTPS é obrigatório.
- Segredos não podem ser enviados no envelope.
- Segredos não devem ser versionados no repositório.
- Material criptográfico não deve ser registrado em logs.
- Metadados do cliente não comprovam identidade.
- Armazenamento em memória não fornece proteção contra replay distribuída.
- Chaves e nonces devem seguir políticas específicas do algoritmo.
- A autenticação e a autorização da aplicação continuam obrigatórias.
- Falhas de autenticação ou integridade devem resultar em rejeição da mensagem.
- Não deve existir fallback silencioso entre algoritmos ou perfis incompatíveis.

## 11. Itens que exigem validação antes do congelamento

Os seguintes pontos permanecem pendentes de validação normativa:

1. Vetores normativos para serialização JSON e AAD.
2. Sequência exata dos campos e contagem de componentes na construção do AAD.
3. Regras completas de escaping e parsing para todos os runtimes.
4. Perfis de autenticação externa para provedores sem AAD.
5. Estratégia de nonce e rotação por algoritmo.
6. Contrato de resposta e correlação.
7. Limites operacionais e comportamento para entradas acima dos limites.
8. Mapeamento de erros por integração HTTP.
9. Vetores cruzados de criptografia e descriptografia entre todas as linguagens.
10. Testes de concorrência e proteção contra replay em armazenamento distribuído.

## 12. Documentação relacionada

- [Visão da arquitetura](../architecture/overview.md)
- [Modelo de segurança](../architecture/security-model.md)
- [Criptografia](encryption.md)
- [Formato do envelope](envelope-format.md)
- [Formato do payload](payload-format.md)
- [Gerenciamento de chaves](key-management.md)
- [Proteção contra replay](replay-protection.md)
- [Códigos de erro](error-codes.md)