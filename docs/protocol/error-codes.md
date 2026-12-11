# Códigos de erro

## 1. Visão geral

A implementação .NET utiliza `SecureRequestErrorCode` para representar falhas de processamento sem depender de mensagens textuais como identificadores de máquina.

Os códigos representam significados semânticos que devem ser preservados nas diferentes implementações do SecureRequest.

Mensagens textuais são informações complementares para diagnóstico e não devem ser utilizadas como substitutas dos códigos.

## 2. Catálogo .NET atual

| Código | Valor | Significado |
|---|---:|---|
| `None` | 0 | Sem erro. |
| `InvalidEnvelope` | 1 | Envelope ausente, malformado ou inválido. |
| `UnsupportedVersion` | 2 | Versão do envelope ou payload não suportada. |
| `UnknownKey` | 3 | Chave não encontrada ou não válida para a mensagem. |
| `InvalidKey` | 4 | Chave inválida para o algoritmo selecionado. |
| `DecryptionFailed` | 5 | Falha durante a operação de descriptografia. |
| `InvalidPayload` | 6 | Payload inválido ou não desserializável. |
| `InvalidTimestamp` | 7 | Timestamp inválido ou fora da tolerância futura. |
| `RequestExpired` | 8 | Mensagem expirada. |
| `ReplayDetected` | 9 | `requestId` já consumido. |
| `UnsupportedAlgorithm` | 10 | Algoritmo não suportado. |
| `InvalidConfiguration` | 11 | Configuração inválida. |
| `AuthenticationFailed` | 12 | Autenticação criptográfica falhou. |
| `EncryptionFailed` | 13 | Operação de criptografia falhou. |

## 3. Estabilidade dos códigos

Os valores numéricos existentes fazem parte do contrato da implementação e devem permanecer estáveis.

Regras para evolução:

- Não renumerar códigos existentes.
- Não reutilizar valores numéricos já atribuídos.
- Adicionar novos códigos utilizando novos valores.
- Preservar o significado dos códigos existentes.
- Manter o mapeamento semântico entre as implementações.

A ordem dos membros no código-fonte não deve ser utilizada como mecanismo de identificação. O valor numérico explícito é a referência.

## 4. Mensagens de erro

Mensagens de erro devem ser consideradas informações complementares ao código.

Elas não devem expor:

- Segredos ou bytes de chaves criptográficas.
- Plaintext ou conteúdo sensível do payload.
- Dados internos de autenticação.
- Detalhes internos do provedor criptográfico.
- Informações sobre material criptográfico ou estado interno que facilitem ataques.
- Detalhes que permitam construir oráculos de descriptografia.

Mensagens destinadas ao consumidor externo devem ser genéricas sempre que detalhes adicionais puderem comprometer a segurança.

Informações técnicas mais detalhadas podem ser registradas internamente, desde que não incluam dados sensíveis.

## 5. Tratamento de falhas

O consumidor deve utilizar o código de erro para determinar o tratamento adequado.

Exemplos:

| Código | Tratamento esperado |
|---|---|
| `InvalidEnvelope` | Rejeitar a mensagem. |
| `UnsupportedVersion` | Rejeitar a versão não suportada. |
| `UnknownKey` | Rejeitar a mensagem e verificar a configuração de chaves. |
| `InvalidKey` | Rejeitar a operação e verificar o material criptográfico. |
| `DecryptionFailed` | Rejeitar a mensagem. |
| `InvalidPayload` | Rejeitar o payload. |
| `InvalidTimestamp` | Rejeitar a mensagem. |
| `RequestExpired` | Rejeitar a mensagem expirada. |
| `ReplayDetected` | Impedir a execução repetida da operação. |
| `UnsupportedAlgorithm` | Rejeitar a operação e verificar a configuração local. |
| `InvalidConfiguration` | Corrigir a configuração antes de processar novas mensagens. |
| `AuthenticationFailed` | Rejeitar a mensagem por falha de autenticação criptográfica. |
| `EncryptionFailed` | Interromper a operação de criptografia e investigar a falha. |

Falhas de infraestrutura, como indisponibilidade de um armazenamento distribuído, também devem impedir o processamento quando a proteção contra replay for obrigatória.

O tratamento específico dessas falhas deve respeitar o contrato da implementação e não deve presumir que toda exceção interna corresponde a um código público específico.

## 6. Resultado de processamento .NET

A implementação utiliza `SecureRequestResult<T>` para representar o resultado de uma operação.

O resultado disponibiliza:

- `IsSuccess`: indica se a operação foi concluída com sucesso.
- `Data`: contém os dados resultantes quando aplicável.
- `ErrorCode`: identifica semanticamente a falha.
- `ErrorMessage`: fornece uma descrição complementar.

O valor `SecureRequestErrorCode.None` representa ausência de erro.

Resultados de falha não devem utilizar `None` como código.

O consumidor deve verificar `IsSuccess` antes de utilizar os dados retornados.

## 7. Interoperabilidade

As implementações em Java, Objective-C, PHP e JavaScript poderão utilizar convenções idiomáticas de cada linguagem.

Entretanto, devem mapear suas falhas para os mesmos significados semânticos definidos neste catálogo.

O mapeamento deve preservar:

- Identificação da categoria da falha.
- Distinção entre erros de estrutura, configuração e criptografia.
- Distinção entre falhas de autenticação, expiração e replay.
- Compatibilidade com futuras extensões do catálogo.

Não é obrigatório que todas as linguagens utilizem os mesmos nomes de classes ou estruturas de resultado.

## 8. Integração HTTP

Um mapeamento HTTP comum será definido separadamente.

Não se deve presumir que cada código de erro corresponde diretamente a um status HTTP específico.

A aplicação integradora é responsável por definir como os resultados do SecureRequest serão representados em suas respostas HTTP.

Essa integração deve evitar a exposição de informações internas e preservar a distinção entre erros semânticos quando isso não comprometer a segurança.

## 9. Evolução do protocolo

Novos códigos poderão ser adicionados conforme surgirem necessidades nas implementações.

Toda extensão deverá:

1. Definir um novo valor numérico.
2. Documentar seu significado.
3. Definir seu comportamento esperado.
4. Atualizar os mapeamentos das implementações relevantes.
5. Preservar a compatibilidade com os códigos existentes.

Os códigos de erro não substituem os mecanismos de versionamento do envelope ou do payload.

## 10. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do envelope](envelope-format.md)
- [Formato do payload](payload-format.md)
- [Criptografia](encryption.md)
- [Proteção contra replay](replay-protection.md)
- [Modelo de segurança](../architecture/security-model.md)