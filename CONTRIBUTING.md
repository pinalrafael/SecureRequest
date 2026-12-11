
# Contribuindo

Obrigado pelo interesse em contribuir com o SecureRequest.

## Princípios

1. Discuta previamente alterações que afetem o protocolo ou a interoperabilidade.
2. Mantenha todas as implementações alinhadas à especificação normativa.
3. Não introduza uma identificação de algoritmo negociada pelo envelope: o algoritmo é definido pela configuração local.
4. Preserve a API .NET centralizada em `SecureRequestProcessor` e `SecureRequestOptions`, salvo decisão explícita de projeto.
5. Não inclua chaves reais, tokens ou dados sensíveis em exemplos, testes ou commits.
6. Toda alteração no formato do envelope, AAD, payload ou autenticação deve atualizar a especificação e os vetores de teste.
7. Inclua testes positivos, negativos, de adulteração, expiração, replay e interoperabilidade quando aplicável.

## Estrutura

- `src/`: implementações por linguagem.
- `tests/`: testes unitários, de segurança e interoperabilidade.
- `examples/`: aplicações demonstrativas.
- `docs/`: especificação e documentação.

## Testes

Execute os testes da implementação que estiver alterando. Para .NET, a suíte está em `src/dotnet/SecureRequest/SecureRequest.Tests/`.

Uma implementação não deve ser considerada interoperável apenas porque consegue descriptografar mensagens produzidas por si própria. Os vetores compartilhados devem ser utilizados para validar mensagens produzidas por outras linguagens.

## Pull requests

Descreva:
- o problema resolvido;
- as mudanças realizadas;
- impactos de compatibilidade;
- testes executados;
- atualizações de documentação e vetores.

Não declare suporte de produção ou interoperabilidade sem evidências de testes.
