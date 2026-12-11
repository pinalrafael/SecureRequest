
# Cenários de teste

Os cenários descrevem fluxos completos de utilização do SecureRequest.

## Cenários básicos

- Criptografar e descriptografar uma mensagem válida.
- Preservar os dados tipados da aplicação.
- Aceitar metadados opcionais.
- Rejeitar envelope vazio ou malformado.
- Rejeitar versão não suportada.
- Rejeitar payload inválido.
- Rejeitar mensagem expirada.
- Rejeitar timestamp futuro além da tolerância.
- Rejeitar `requestId` já consumido.
- Rejeitar a mesma mensagem em tentativas concorrentes.

## Chaves

- Uma chave configurada com `keyId` externo.
- Uma chave configurada sem `keyId` externo, quando permitido.
- Múltiplas chaves com seleção explícita.
- Identificador desconhecido.
- Chave fora do intervalo de validade.
- Identificadores duplicados na configuração.

## Extensões futuras

Cenários de requisição/resposta protegidas, correlação, retries e integração HTTP serão especificados quando o contrato de resposta estiver definido.
