
# Gerenciamento de chaves

## Identificadores

- `keyId` é um identificador público usado para selecionar uma chave.
- O segredo da chave nunca é enviado no envelope.
- O algoritmo é configurado localmente e não é anunciado pela mensagem.
- Quando há uma única chave configurada, o `keyId` externo pode ser omitido se `IncludeKeyId` estiver desabilitado.
- Quando há múltiplas chaves configuradas, o identificador externo é necessário para selecionar uma chave sem tentar todas sequencialmente.

## Configuração .NET

`SecureRequestOptions.Keys` contém as chaves conhecidas pelo processador. Cada `SecureRequestKey` possui identificador, bytes da chave e, opcionalmente, limites de validade (`ValidFrom` e `ValidUntil`).

A configuração deve garantir identificadores únicos e intervalos de validade coerentes. Para criptografar, deve existir exatamente uma chave ativa no instante da operação.

## Rotação

A rotação deve permitir sobreposição controlada: a chave nova passa a ser usada para novas mensagens, enquanto chaves anteriores permanecem disponíveis para descriptografar mensagens ainda válidas.

A política operacional deve definir:
- quando uma chave passa a ser utilizada para novas mensagens;
- por quanto tempo chaves antigas continuam aceitas;
- como distribuir a configuração de forma segura;
- como revogar uma chave comprometida;
- como coordenar rotação com a validade máxima das mensagens.

## Armazenamento

Chaves de produção devem vir de secret manager, cofre de chaves ou mecanismo seguro equivalente. Não armazene segredos reais em arquivos versionados, exemplos, logs ou mensagens de erro.

## Limites de confiança

`keyId` não autentica o cliente. A autenticação criptográfica demonstra que a mensagem foi produzida por alguém que teve acesso à chave correspondente, mas não substitui identidade individual, autorização ou controles de revogação por usuário/dispositivo.
