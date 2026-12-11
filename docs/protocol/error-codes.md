
# Códigos de erro

A implementação .NET utiliza `SecureRequestErrorCode` para representar falhas sem depender de mensagens textuais como identificadores de máquina.

## Catálogo .NET atual

| Código | Valor | Significado |
|---|---:|---|
| `None` | 0 | Sem erro. |
| `InvalidEnvelope` | 1 | Envelope ausente, malformado ou inválido. |
| `UnsupportedVersion` | 2 | Versão do envelope ou payload não suportada. |
| `UnknownKey` | 3 | Chave não encontrada ou não válida para a mensagem. |
| `InvalidKey` | 4 | Chave inválida. |
| `DecryptionFailed` | 5 | Falha de descriptografia. |
| `InvalidPayload` | 6 | Payload inválido ou não desserializável. |
| `InvalidTimestamp` | 7 | Timestamp inválido ou fora da tolerância futura. |
| `RequestExpired` | 8 | Mensagem expirada. |
| `ReplayDetected` | 9 | `requestId` já consumido. |
| `UnsupportedAlgorithm` | 10 | Algoritmo não suportado. |
| `InvalidConfiguration` | 11 | Configuração inválida. |
| `AuthenticationFailed` | 12 | Autenticação criptográfica falhou. |
| `EncryptionFailed` | 13 | Operação de criptografia falhou. |

Os valores numéricos existentes devem permanecer estáveis. Novos códigos devem ser adicionados sem renumerar os anteriores.

## Mensagens externas

Mensagens de erro não devem expor chaves, plaintext, detalhes internos do provedor ou informações que facilitem oráculos de descriptografia.

## Interoperabilidade

As outras linguagens poderão utilizar convenções idiomáticas, mas devem mapear suas falhas para os mesmos significados semânticos. Um mapeamento HTTP comum será definido separadamente; não se deve presumir que cada erro corresponde diretamente a um status HTTP específico.
