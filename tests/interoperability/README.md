
# Testes de interoperabilidade

Os testes de interoperabilidade verificam se uma implementação consegue consumir mensagens produzidas por outra linguagem.

## Objetivo

Não basta que cada linguagem criptografe e descriptografe suas próprias mensagens. Todas devem produzir bytes compatíveis.

## Matriz esperada

| Produtor | Consumidor | Resultado |
|---|---|---|
| .NET | .NET | Sucesso |
| .NET | Java | Sucesso |
| Java | PHP | Sucesso |
| JavaScript | .NET | Sucesso |
| Objective-C | JavaScript | Sucesso |

A matriz será ampliada conforme as implementações estiverem disponíveis.

## Dados a validar

- JSON e UTF-8;
- envelope textual e Base64 externo;
- nomes e valores dos componentes;
- Base64URL sem padding;
- seleção de chave;
- AAD;
- nonce, ciphertext e tag;
- validação de timestamp e payload.

Utilize apenas vetores fictícios e reprodutíveis. Registre a versão da especificação e do perfil criptográfico usado em cada vetor.
