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

O `keyId` não deve conter informações sensíveis nem ser utilizado como mecanismo de autenticação.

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

A implementação deve preservar uma cópia consistente do material criptográfico utilizado pelo processador, evitando que alterações externas na configuração modifiquem silenciosamente o comportamento de operações em andamento.

Para criptografar, deve existir exatamente uma chave válida no instante da operação.

A seleção da chave deve considerar os limites de validade configurados.

Não deve haver seleção aleatória entre chaves nem fallback silencioso para outro segredo.

Para descriptografar, a chave deve ser identificada conforme as regras do envelope e da configuração local, respeitando também sua validade no instante de criação da mensagem.

A configuração deve diferenciar claramente a chave destinada à emissão de novas mensagens das chaves mantidas para aceitação de mensagens anteriores.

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

A política de validade deve considerar a janela máxima de aceitação das mensagens, incluindo o `RequestLifetime` e o `AllowedClockSkew`.

Não se deve presumir que uma chave expirada possa ser utilizada indefinidamente apenas porque a mensagem foi criada durante seu período de validade.

As regras de aceitação devem ser aplicadas de maneira consistente por todas as implementações interoperáveis.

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
- Como identificar a chave ativa para emissão de novas mensagens.

A sobreposição não deve permitir que duas chaves sejam simultaneamente selecionadas para criptografia no mesmo instante.

A existência de múltiplas chaves válidas deve ser acompanhada de uma estratégia explícita de seleção da chave de emissão.

A chave anterior deve permanecer disponível somente pelo período necessário à aceitação de mensagens emitidas anteriormente.

A rotação de uma chave não altera automaticamente mensagens já emitidas e não invalida dados que tenham sido previamente descriptografados.

## 5. Revogação

Uma chave comprometida deve ser revogada imediatamente.

A revogação deve incluir:

- Interromper sua utilização para novas mensagens.
- Remover sua aceitação nas aplicações que precisam rejeitá-la.
- Distribuir a configuração atualizada para todas as instâncias.
- Investigar mensagens potencialmente comprometidas.
- Avaliar a necessidade de gerar e distribuir uma nova chave.
- Verificar se existem dados ou sistemas que ainda dependem da chave comprometida.

A remoção de uma chave da configuração impede sua seleção pelo processador, mas não invalida automaticamente mensagens já descriptografadas ou dados previamente obtidos.

A política de revogação deve considerar que uma chave compartilhada entre vários clientes não permite identificar individualmente qual deles produziu determinada mensagem.

A revogação deve ser tratada como uma alteração operacional coordenada. Instâncias que continuem utilizando configurações antigas podem continuar aceitando uma chave que deveria estar revogada.

Em caso de comprometimento, a simples rotação não recupera a confidencialidade de mensagens que já tenham sido expostas ao detentor da chave anterior.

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

As aplicações devem evitar manter cópias desnecessárias do material criptográfico em memória.

A limpeza de buffers temporários é uma medida de redução de exposição, mas não garante a remoção de todas as cópias existentes no ambiente de execução.

A biblioteca não substitui a infraestrutura responsável pelo armazenamento seguro, provisionamento, distribuição, rotação e revogação das chaves.

## 7. Requisitos criptográficos

O segredo deve possuir tamanho e características compatíveis com o algoritmo configurado.

Para o perfil AES-256-GCM:

- A chave deve possuir exatamente 32 bytes.
- A chave deve ser gerada por um gerador criptograficamente seguro.
- Não reutilize uma chave para finalidades criptográficas incompatíveis.
- Preserve a confidencialidade e a integridade do material criptográfico.
- Garanta a unicidade dos nonces utilizados com a mesma chave.

A reutilização de nonce com a mesma chave AES-GCM compromete as garantias de segurança do algoritmo.

A implementação inicial utiliza geração aleatória de nonce de 96 bits.

A rotação deve considerar também o volume de mensagens processadas, a estratégia de geração de nonces e a quantidade acumulada de operações realizadas com cada chave.

O gerenciamento de chaves deve considerar as propriedades específicas do algoritmo selecionado. Os requisitos do AES-256-GCM não devem ser tratados como requisitos universais de todos os provedores personalizados.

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

O compartilhamento de uma chave simétrica entre múltiplos participantes amplia o impacto potencial de seu comprometimento.

A arquitetura de distribuição deve considerar o nível de confiança atribuído a cada participante e limitar o compartilhamento de segredos sempre que possível.

## 9. Interoperabilidade

Todas as implementações devem compartilhar configurações compatíveis quanto a:

- Identificadores das chaves.
- Bytes dos segredos.
- Algoritmo criptográfico selecionado.
- Intervalos de validade.
- Política de rotação.
- Regras de revogação.
- Codificação e interpretação do `keyId`.
- Critérios de seleção das chaves para criptografia e descriptografia.

O identificador da chave não deve ser utilizado para inferir ou selecionar automaticamente o algoritmo criptográfico.

As aplicações devem estar configuradas previamente com perfis compatíveis. Não deve existir tentativa automática de algoritmos alternativos.

As implementações devem respeitar as mesmas regras de validade e aceitação de mensagens, evitando que uma aplicação aceite uma chave que outra já considera expirada ou revogada.

## 10. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do envelope](envelope-format.md)
- [Criptografia](encryption.md)
- [Proteção contra replay](replay-protection.md)
- [Modelo de segurança](../architecture/security-model.md)
- [Ciclo de vida e Dependency Injection](../architecture/lifecycle-and-dependency-injection.md)