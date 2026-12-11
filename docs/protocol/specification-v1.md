
# SecureRequest Protocol v1

**Status:** especificação de trabalho em desenvolvimento. Antes de declarar interoperabilidade ou prontidão para produção, todos os detalhes normativos devem ser validados por vetores cruzados e revisão de segurança.

## 1. Convenções

- Texto: UTF-8.
- Payload: JSON.
- Componentes binários: Base64URL sem padding.
- Codificação externa do envelope: Base64 padrão sobre o texto UTF-8.
- Identificador do formato: `SR1`.
- Algoritmo: definido exclusivamente na configuração local das partes; não é anunciado no payload ou envelope.
- Componentes do envelope: identificados por nome.

## 2. Payload

Estrutura de referência:

```json
{
  "version": 1,
  "requestId": "UUID",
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

Campos:
- `version`: versão do esquema do payload.
- `requestId`: identificador único da mensagem.
- `keyId`: identificador da chave utilizada; deve corresponder à chave selecionada.
- `createdAt`: Unix timestamp em segundos.
- `data`: dados da aplicação.
- `meta`: metadados opcionais fornecidos pelo cliente; não são prova de identidade.

Não existe campo de expiração controlado pelo cliente. O destinatário calcula a validade utilizando sua configuração de tempo de vida e tolerância de relógio.

## 3. Envelope

Formato lógico:

```text
SR1|keyId|name=value|name=value|...
```

Perfil AES-GCM:

```text
SR1|KEY_2026_01|ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

Com chave única e identificador externo omitido:

```text
SR1||ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

O texto completo do envelope é UTF-8 e depois Base64 padrão para transporte.

### 3.1 Componentes nomeados

- A ordem dos componentes não é semanticamente significativa.
- Componentes duplicados são inválidos.
- Componentes desconhecidos são rejeitados.
- Os nomes devem utilizar `[A-Za-z0-9._-]+`.
- Os valores binários são Base64URL sem padding.
- Os componentes obrigatórios dependem do algoritmo configurado.

No perfil AES-GCM:
- `ct`: ciphertext;
- `iv`: nonce;
- `tag`: tag de autenticação.

## 4. Seleção de algoritmo e chave

- O algoritmo é configurado localmente nas duas partes.
- Não existe negociação nem fallback automático de algoritmo.
- O destinatário não deve tentar vários algoritmos ou descriptografar sequencialmente com todas as chaves.
- `keyId` externo é um seletor público, não um segredo.
- Se houver múltiplas chaves, `keyId` externo é necessário.
- Após descriptografar, o `keyId` interno deve corresponder à chave selecionada.
- A validade temporal da chave deve ser verificada.

## 5. Criptografia e autenticação

AES-256-GCM é o perfil padrão inicial:
- chave de 32 bytes;
- nonce de 12 bytes;
- tag de 16 bytes.

Esses são requisitos do algoritmo, não limites universais do protocolo.

Quando o perfil utiliza AAD, os campos externos definidos pelo protocolo são autenticados por uma representação canônica. A implementação .NET utiliza uma codificação de strings UTF-8 prefixadas pelo tamanho uint32 big-endian e nomes de componentes ordenados ordinalmente. A validação cruzada dessa representação deve ser feita por vetores compartilhados antes de congelar formalmente a especificação.

Algoritmos sem AAD nativo exigem mecanismo de autenticação externa seguro, como HMAC com chave independente/derivada ou autenticador personalizado. Não deve existir downgrade automático nem modo sem autenticação no perfil normal.

## 6. Validação de tempo

O payload contém `createdAt` em Unix seconds. O destinatário utiliza:
- `RequestLifetime`: tempo máximo de vida;
- `AllowedClockSkew`: tolerância de relógio.

A expiração é calculada localmente pelo destinatário. Timestamps futuros além da tolerância devem ser rejeitados.

## 7. Replay protection

Após autenticação e validação da mensagem, o destinatário deve consumir `requestId` atomicamente antes de executar a operação protegida. Em múltiplas instâncias, o armazenamento deve ser compartilhado.

O mecanismo de replay não substitui idempotência ou autorização.

## 8. Respostas

O envelope pode ser reutilizado para transportar conteúdo protegido em respostas. O contrato completo de resposta, correlação com a requisição, tratamento de erros e política de retry ainda precisa de especificação própria. Não se deve inferir um formato de resposta diferente do contrato já definido.

## 9. Limites operacionais

Limites de tamanho do envelope, quantidade de componentes e profundidade JSON podem ser configurados para proteger recursos. Eles não definem tamanhos criptográficos universais. Cada provedor valida seus próprios requisitos.

## 10. Segurança operacional

- HTTPS é obrigatório.
- Segredos não podem ser enviados no envelope.
- Segredos não devem ser versionados nem registrados em logs.
- Metadados do cliente não comprovam identidade.
- Armazenamento em memória não fornece replay protection distribuída.
- Chaves e nonces devem seguir políticas específicas do algoritmo.

## 11. Itens que exigem validação antes do congelamento

- Vetores normativos para serialização e AAD.
- Regras completas de escaping e parsing para todos os runtimes.
- Perfis de autenticação externa para provedores sem AAD.
- Estratégia de nonce e rotação por algoritmo.
- Contrato de resposta e correlação.
- Limites operacionais e mapeamento de erros por integração HTTP.
