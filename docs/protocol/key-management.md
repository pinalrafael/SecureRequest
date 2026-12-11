# Gerenciamento de chaves

## 1. Identificadores

O `keyId` identifica publicamente uma chave criptográfica e permite selecionar a chave correspondente durante a descriptografia.

Regras:

- `keyId` é um identificador público, não um segredo.
- O segredo da chave nunca é enviado no envelope.
- O algoritmo é configurado localmente e não é anunciado pela mensagem.
- O identificador externo deve corresponder ao `Id` de uma chave configurada.
- Quando há uma única chave configurada, o `keyId` externo pode ser omitido se `IncludeKeyId` estiver desabilitado.
- Quando há múltiplas chaves configuradas, o identificador externo é necessário para selecionar uma chave sem tentar todas sequencialmente.

O identificador deve ser único dentro da configuração utilizada pelo processador.

A alteração de um `keyId` deve ser tratada como uma alteração de identificação da chave, mesmo quando os bytes do segredo permanecem iguais.

## 2. Configuração .NET

A propriedade `SecureRequestOptions.Keys` contém as chaves conhecidas pelo processador.

Cada `SecureRequestKey` possui:

- `Id`: identificador público da chave.
- `Value`: bytes do segredo criptográfico.
- `ValidFrom`: início opcional da validade.
- `ValidUntil`: término opcional da validade.

A configuração deve garantir:

- Identificadores não vazios e únicos.
- Segredos com tamanho compatível com o algoritmo selecionado.
- Intervalos de validade coerentes.
- Ausência de modificações nos bytes das chaves enquanto o processador estiver em utilização.

Para criptografar, deve existir exatamente uma chave válida no instante da operação.

A seleção da chave deve considerar os limites de validade configurados.

Não deve haver seleção aleatória entre chaves nem fallback silencioso para outro segredo.

## 3. Validade das chaves

Os limites `ValidFrom` e `ValidUntil` determinam o intervalo em que uma chave pode ser utilizada, conforme as regras de validade da implementação.

Uma chave pode ter:

- Apenas `ValidFrom`, indicando quando começa a ser válida.
- Apenas `ValidUntil`, indicando quando deixa de ser válida.
- Ambos os limites, definindo um intervalo.
- Nenhum limite, quando não há restrição temporal explícita na configuração.

Os limites devem ser definidos de maneira consistente entre as aplicações que compartilham a configuração criptográfica.

A validade da chave e a validade de uma mensagem são controles diferentes:

- A validade da chave determina quando ela pode ser utilizada.
- A validade da mensagem é determinada pelas regras de timestamp e `RequestLifetime` do protocolo.

Uma chave antiga pode precisar continuar disponível para descriptografar mensagens emitidas antes da rotação, desde que ainda esteja dentro das condições de aceitação.

## 4. Rotação de chaves

A rotação deve permitir sobreposição controlada entre chaves.

O fluxo recomendado é:

1. Gerar uma nova chave em ambiente seguro.
2. Distribuir a nova configuração para as aplicações envolvidas.
3. Configurar a chave nova para utilização nas novas mensagens.
4. Manter a chave anterior disponível para descriptografar mensagens ainda válidas.
5. Aguardar o término da janela de aceitação das mensagens emitidas com a chave anterior.
6. Remover a chave antiga da configuração quando não for mais necessária.

A política operacional deve definir:

- Quando uma chave passa a ser utilizada para novas mensagens.
- Por quanto tempo chaves antigas continuam aceitas.
- Como distribuir a configuração de forma segura.
- Como revogar uma chave comprometida.
- Como coordenar a rotação com a validade máxima das mensagens.
- Como sincronizar a alteração entre todas as instâncias envolvidas.

A sobreposição não deve permitir que duas chaves sejam simultaneamente selecionadas para criptografia no mesmo instante.

## 5. Revogação

Uma chave comprometida deve ser revogada imediatamente.

A revogação deve incluir:

- Interromper sua utilização para novas mensagens.
- Remover sua aceitação nas aplicações que precisam rejeitá-la.
- Distribuir a configuração atualizada para todas as instâncias.
- Investigar mensagens potencialmente comprometidas.
- Avaliar a necessidade de gerar e distribuir uma nova chave.

A remoção de uma chave da configuração impede sua seleção pelo processador, mas não invalida automaticamente mensagens já descriptografadas ou dados previamente obtidos.

A política de revogação deve considerar que uma chave compartilhada entre vários clientes não permite identificar individualmente qual deles produziu determinada mensagem.

## 6. Armazenamento e distribuição

Chaves de produção devem ser obtidas de um secret manager, cofre de chaves ou mecanismo seguro equivalente.

Não armazene segredos reais em:

- Arquivos versionados.
- Repositórios públicos.
- Exemplos de código.
- Logs.
- Mensagens de erro.
- Documentação pública.
- Configurações distribuídas sem proteção adequada.

A distribuição deve utilizar canais protegidos e controles de acesso apropriados.

O acesso aos segredos deve ser limitado às aplicações e aos processos que realmente precisam utilizá-los.

Sempre que possível, prefira mecanismos que permitam rotação e revogação sem expor os segredos em texto simples durante operações administrativas.

## 7. Requisitos criptográficos

O segredo deve possuir tamanho e características compatíveis com o algoritmo configurado.

Para o perfil AES-256-GCM:

- A chave deve possuir exatamente 32 bytes.
- A chave deve ser gerada por um gerador criptograficamente seguro.
- Não reutilize uma chave para finalidades criptográficas incompatíveis.
- Preserve a confidencialidade e a integridade do material criptográfico.
- Garanta a unicidade dos nonces utilizados com a mesma chave.

A reutilização de nonce com a mesma chave AES-GCM compromete as garantias de segurança do algoritmo.

A rotação deve considerar também o volume de mensagens processadas e a política de geração de nonces.

## 8. Limites de confiança

O `keyId` não autentica o cliente.

A autenticação criptográfica demonstra que a mensagem foi produzida por alguém que teve acesso à chave correspondente, mas não substitui:

- Identidade individual.
- Autenticação de usuário ou dispositivo.
- Autorização por operação.
- Controle de acesso.
- Revogação individual.
- Auditoria de ações.

Quando vários clientes compartilham a mesma chave, o servidor não consegue distinguir criptograficamente qual cliente específico produziu a mensagem.

Para aplicações que exigem identidade individual, devem ser utilizados mecanismos adicionais de autenticação e autorização.

## 9. Interoperabilidade

Todas as implementações devem compartilhar configurações compatíveis quanto a:

- Identificadores das chaves.
- Bytes dos segredos.
- Algoritmo criptográfico selecionado.
- Intervalos de validade.
- Política de rotação.
- Regras de revogação.
- Codificação e interpretação do `keyId`.

O identificador da chave não deve ser utilizado para inferir ou selecionar automaticamente o algoritmo criptográfico.

As aplicações devem estar configuradas previamente com perfis compatíveis. Não deve existir tentativa automática de algoritmos alternativos.

## 10. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do envelope](envelope-format.md)
- [Criptografia](encryption.md)
- [Proteção contra replay](replay-protection.md)
- [Modelo de segurança](../architecture/security-model.md)
- [Ciclo de vida e Dependency Injection](../architecture/lifecycle-and-dependency-injection.md)