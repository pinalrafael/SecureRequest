
# Testes de segurança

Os testes de segurança devem validar tanto rejeições esperadas quanto comportamento concorrente e falhas operacionais.

## Criptografia e integridade

- Chave incorreta.
- Ciphertext adulterado.
- Nonce ou tag inválidos.
- Componente ausente, duplicado ou desconhecido.
- `keyId` externo alterado.
- Nomes de componentes alterados.
- AAD divergente.
- Base64/Base64URL inválido ou não canônico.

## Validação temporal

- Timestamp válido.
- Timestamp futuro dentro e fora da tolerância.
- Requisição expirada.
- Limites extremos representáveis de timestamp.
- Validade da chave em relação ao instante da mensagem.

## Replay

- Reutilização sequencial do mesmo `requestId`.
- Duas tentativas concorrentes para o mesmo identificador.
- Falha ou indisponibilidade do armazenamento.
- Expiração do registro no momento apropriado.
- Comportamento em múltiplas instâncias com armazenamento compartilhado.

## Configuração

- Ausência de chave.
- Identificadores duplicados ou inválidos.
- Intervalos de validade inconsistentes.
- Ausência do replay store quando obrigatório.
- Algoritmo ou perfil de autenticação não suportado.

Nunca utilize chaves reais ou dados sensíveis nos testes.
