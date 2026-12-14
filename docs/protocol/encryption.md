# Criptografia

## 1. Seleção do algoritmo

O algoritmo criptográfico é selecionado exclusivamente pela configuração local das aplicações que utilizam SecureRequest.

Seu identificador não é enviado no payload nem anunciado no envelope.

As partes envolvidas na comunicação precisam estar configuradas com perfis criptográficos compatíveis.

Não deve existir tentativa automática de algoritmos alternativos ou fallback silencioso.

A configuração do algoritmo faz parte do contrato operacional entre as aplicações.

Cada implementação deve documentar os algoritmos efetivamente suportados, seus parâmetros e suas condições de utilização.

## 2. AES-256-GCM

AES-256-GCM é o perfil criptográfico padrão definido para a implementação inicial do SecureRequest.

É um algoritmo de criptografia autenticada com dados associados (AEAD — Authenticated Encryption with Associated Data), oferecendo:

- Confidencialidade do conteúdo criptografado.
- Autenticação dos dados protegidos.
- Integridade do ciphertext.
- Autenticação dos dados adicionais fornecidos por meio de AAD.

A descriptografia somente pode ser considerada bem-sucedida quando a autenticação criptográfica for validada.

### 2.1. Parâmetros exigidos

| Parâmetro | Tamanho |
|---|---:|
| Chave | 32 bytes |
| Nonce | 12 bytes |
| Tag de autenticação | 16 bytes |

Esses tamanhos são requisitos do perfil AES-256-GCM, não limites globais do protocolo.

Cada provedor deve validar os requisitos específicos do algoritmo que implementa.

A implementação .NET utiliza a API criptográfica nativa da plataforma, especificando explicitamente o tamanho da tag de autenticação.

### 2.2. Componentes do envelope

A implementação AES-256-GCM utiliza os seguintes componentes:

| Componente | Conteúdo |
|---|---|
| `ct` | Ciphertext. |
| `iv` | Nonce utilizado na operação. |
| `tag` | Tag de autenticação. |

Os valores binários são codificados em Base64URL sem padding antes de serem incluídos no envelope.

Os nomes dos componentes são definidos pelo perfil criptográfico e devem ser utilizados de maneira consistente pelas implementações interoperáveis.

O componente `ct` possui o mesmo tamanho em bytes do plaintext original, pois o AES-GCM não adiciona padding ao conteúdo.

A tag é transmitida separadamente do ciphertext.

### 2.3. Processo de criptografia

O processo de criptografia deve:

1. Validar o tamanho da chave.
2. Gerar um nonce conforme a estratégia definida pelo perfil.
3. Alocar os buffers necessários para ciphertext e tag.
4. Executar a operação AES-GCM utilizando o plaintext, a chave, o nonce e o AAD.
5. Produzir os componentes `ct`, `iv` e `tag`.
6. Disponibilizar os componentes para a construção do envelope.

Se a operação falhar, os buffers temporários de criptografia devem ser descartados e, quando aplicável, limpos.

### 2.4. Processo de descriptografia

O processo de descriptografia deve:

1. Validar a presença e a quantidade dos componentes obrigatórios.
2. Rejeitar componentes desconhecidos.
3. Validar o tamanho da chave.
4. Validar o tamanho do nonce.
5. Validar o tamanho da tag.
6. Executar a descriptografia e validar a autenticação.
7. Disponibilizar o plaintext somente após a conclusão bem-sucedida da autenticação.

Se a autenticação falhar, o plaintext parcial não deve ser disponibilizado ao chamador.

Os buffers temporários que contenham dados parcialmente descriptografados devem ser limpos antes da propagação da falha.

## 3. Nonce

Um nonce GCM não pode ser reutilizado com a mesma chave.

A reutilização pode comprometer gravemente a confidencialidade e a integridade das mensagens.

A geração, estratégia de unicidade, limites de utilização e rotação devem ser avaliados de acordo com a implementação e o ambiente.

A implementação inicial utiliza geração aleatória de nonce de 96 bits por operação de criptografia.

A geração aleatória reduz a probabilidade de colisão, mas não elimina a necessidade de uma política de utilização e rotação das chaves.

A unicidade do nonce é uma propriedade obrigatória do uso seguro do AES-GCM, não apenas uma recomendação de implementação.

### 3.1. Política de utilização

Aplicações devem considerar:

- Quantidade total de operações realizadas com cada chave.
- Probabilidade acumulada de colisão dos nonces aleatórios.
- Frequência de utilização da chave.
- Tempo de vida operacional da chave.
- Procedimentos de rotação e revogação.
- Possibilidade de múltiplas instâncias gerarem nonces utilizando a mesma chave.

Aplicações distribuídas devem considerar todas as instâncias que compartilham uma mesma chave ao avaliar os limites de utilização.

A simples geração aleatória de nonces em cada instância não constitui uma garantia absoluta de unicidade.

### 3.2. Concorrência

Operações concorrentes devem gerar nonces independentes e não devem compartilhar estado criptográfico mutável de maneira insegura.

A implementação deve preservar o isolamento entre as operações, inclusive quando múltiplas chamadas utilizarem simultaneamente a mesma chave.

Os testes automatizados devem verificar a geração de nonces, a recuperação independente das mensagens e o comportamento com dados autenticados distintos.

## 4. Additional Authenticated Data (AAD)

No perfil AES-GCM, os metadados externos definidos pelo protocolo são vinculados à operação por meio de Additional Authenticated Data (AAD).

O AAD:

- Não é criptografado.
- É autenticado juntamente com o conteúdo protegido.
- Deve ser reconstruído de maneira idêntica durante a descriptografia.
- Não pode ser alterado sem invalidar a autenticação.

O AAD permite vincular informações externas ao conteúdo criptografado sem incorporá-las ao plaintext.

### 4.1. Representação canônica

A representação canônica deve ser idêntica em todas as linguagens.

A construção utiliza:

- Codificação UTF-8.
- Prefixos de tamanho com inteiros sem sinal de 32 bits em big-endian.
- Ordenação determinística dos nomes dos componentes.
- Representação consistente da versão do envelope.
- Representação consistente do identificador externo da chave.

Alterações nos valores autenticados devem resultar em falha na validação criptográfica.

O mesmo conteúdo de AAD utilizado na criptografia deve ser fornecido na descriptografia.

Consulte a [especificação v1](specification-v1.md) para obter as regras completas de construção do AAD.

## 5. Algoritmos personalizados

A abstração `ISecureRequestAlgorithm` permite implementar provedores criptográficos personalizados.

Cada provedor deve:

- Declarar os nomes dos componentes utilizados.
- Validar os tamanhos e parâmetros próprios do algoritmo.
- Implementar corretamente criptografia e descriptografia.
- Processar os dados autenticados adicionais recebidos.
- Suportar chamadas concorrentes quando utilizado por um processador compartilhado.
- Respeitar o contrato de propriedade e imutabilidade dos buffers.
- Evitar disponibilizar plaintext antes da conclusão da autenticação.
- Limpar buffers temporários sensíveis quando necessário.
- Disponibilizar vetores de teste reproduzíveis.

Um algoritmo personalizado não deve ser considerado compatível apenas por produzir um envelope sintaticamente válido.

É necessário seguir o contrato de autenticação configurado e garantir interoperabilidade com as demais implementações.

A seleção de um algoritmo personalizado deve ser explícita na configuração local.

A biblioteca não deve presumir que algoritmos personalizados oferecem as mesmas propriedades de segurança do AES-256-GCM. Essas propriedades devem ser documentadas e verificadas individualmente.

## 6. Autenticação e integridade

As mensagens protegidas devem utilizar mecanismos criptográficos de autenticação e integridade.

Não utilize um modo sem autenticação para proteger mensagens.

A configuração deve corresponder a uma estratégia efetivamente suportada pelo provedor utilizado.

A existência de um identificador de modo de autenticação na API não significa, isoladamente, que sua implementação esteja disponível.

Quando for necessário utilizar HMAC, devem ser utilizadas chaves separadas ou derivadas adequadamente, por exemplo, por meio de HKDF.

Não reutilize indiscriminadamente a mesma chave entre mecanismos criptográficos com finalidades diferentes.

A autenticação criptográfica não substitui a autenticação da identidade do cliente ou a autorização para acessar recursos da aplicação.

## 7. Falhas criptográficas

Falhas durante criptografia, descriptografia ou autenticação devem resultar na rejeição da operação.

Em particular:

- Nonce inválido deve ser rejeitado.
- Chave incompatível deve ser rejeitada.
- Componentes obrigatórios ausentes devem ser rejeitados.
- Componentes desconhecidos devem ser rejeitados.
- Quantidade incompatível de componentes deve ser rejeitada.
- Tag inválida deve resultar em falha de autenticação.
- Ciphertext alterado deve resultar em falha de autenticação.
- Dados autenticados alterados devem resultar em falha de autenticação.
- Algoritmos incompatíveis não devem provocar fallback automático.

Os dados descriptografados somente devem ser utilizados depois da validação bem-sucedida da autenticação.

Falhas de autenticação não devem permitir a utilização de plaintext parcial.

Exceções internas do provedor criptográfico podem variar entre plataformas e implementações. O contrato do protocolo deve tratar essas diferenças sem depender de tipos específicos de exceção.

## 8. Gerenciamento e proteção de buffers

O material criptográfico e os dados temporários devem receber tratamento compatível com sua sensibilidade.

As implementações devem:

- Evitar cópias desnecessárias de chaves e plaintext.
- Limpar buffers temporários quando deixarem de ser necessários.
- Limpar buffers de plaintext parcial em caso de falha de autenticação.
- Evitar registrar chaves, plaintext ou material criptográfico em logs.
- Respeitar a propriedade dos buffers fornecidos pelos chamadores.
- Não modificar buffers de entrada que pertençam ao chamador.

A limpeza de buffers reduz a exposição de dados sensíveis na memória, mas não representa uma garantia absoluta de remoção de todas as cópias existentes no ambiente de execução.

## 9. Considerações de segurança

- Utilize chaves geradas por mecanismos criptograficamente seguros.
- Proteja o material criptográfico contra acesso não autorizado.
- Implemente políticas de rotação e revogação.
- Evite reutilização de nonce sob a mesma chave.
- Considere os limites de utilização do AES-GCM.
- Não distribua segredos simétricos esperando que clientes não consigam extraí-los.
- Utilize HTTPS mesmo quando o conteúdo da aplicação estiver criptografado.
- Não considere criptografia uma substituição para autenticação e autorização.
- Não exponha detalhes internos de falhas criptográficas desnecessariamente.
- Não utilize algoritmos personalizados sem avaliação de segurança e interoperabilidade.

## 10. Testes e interoperabilidade

As implementações criptográficas devem possuir testes automatizados que verifiquem, no mínimo:

- Criptografia e descriptografia de conteúdo válido.
- Preservação de payloads binários.
- Tratamento de payloads vazios.
- Integridade do ciphertext.
- Integridade da tag.
- Integridade do nonce.
- Autenticação do AAD.
- Rejeição de chaves e componentes inválidos.
- Comportamento diante de operações canceladas.
- Isolamento de operações concorrentes.
- Tratamento de payloads de tamanhos variados.

Implementações em linguagens diferentes devem utilizar vetores de teste compartilhados para comprovar a interoperabilidade.

A compatibilidade deve ser verificada sobre os bytes efetivamente produzidos, incluindo nonce, ciphertext, tag e AAD.

## 11. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do envelope](envelope-format.md)
- [Gerenciamento de chaves](key-management.md)
- [Proteção contra replay](replay-protection.md)
- [Modelo de segurança](../architecture/security-model.md)