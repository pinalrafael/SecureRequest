# Criptografia

## 1. Seleção do algoritmo

O algoritmo criptográfico é selecionado exclusivamente pela configuração local das aplicações que utilizam SecureRequest.

Seu identificador não é enviado no payload nem anunciado no envelope.

As partes envolvidas na comunicação precisam estar configuradas com perfis criptográficos compatíveis.

Não deve existir tentativa automática de algoritmos alternativos ou fallback silencioso.

A configuração do algoritmo faz parte do contrato operacional entre as aplicações.

## 2. AES-256-GCM

AES-256-GCM é o perfil criptográfico padrão definido para a implementação inicial do SecureRequest.

É um algoritmo de criptografia autenticada (AEAD), oferecendo confidencialidade e autenticação dos dados protegidos.

### Parâmetros exigidos

| Parâmetro | Tamanho |
|---|---:|
| Chave | 32 bytes |
| Nonce | 12 bytes |
| Tag de autenticação | 16 bytes |

Esses tamanhos são requisitos do AES-256-GCM, não limites globais do protocolo.

Cada provedor deve validar os requisitos específicos do algoritmo que implementa.

### Componentes do envelope

A implementação AES-256-GCM utiliza os seguintes componentes:

| Componente | Conteúdo |
|---|---|
| `ct` | Ciphertext. |
| `iv` | Nonce utilizado na operação. |
| `tag` | Tag de autenticação. |

Os valores binários são codificados em Base64URL sem padding antes de serem incluídos no envelope.

## 3. Nonce

Um nonce GCM não pode ser reutilizado com a mesma chave.

A reutilização pode comprometer gravemente a confidencialidade e a integridade das mensagens.

A geração, estratégia de unicidade, limites de utilização e rotação devem ser avaliados de acordo com a implementação e o ambiente.

A implementação inicial utiliza geração aleatória de nonce de 96 bits.

A geração aleatória reduz a probabilidade de colisão, mas não elimina a necessidade de uma política de utilização e rotação das chaves.

Aplicações com alto volume de mensagens devem considerar cuidadosamente os limites de utilização de cada chave.

## 4. Additional Authenticated Data (AAD)

No perfil AES-GCM, os metadados externos definidos pelo protocolo são vinculados à operação por meio de Additional Authenticated Data (AAD).

O AAD:

- Não é criptografado.
- É autenticado juntamente com o conteúdo protegido.
- Deve ser reconstruído de maneira idêntica durante a descriptografia.
- Não pode ser alterado sem invalidar a autenticação.

### Representação canônica

A representação canônica deve ser idêntica em todas as linguagens.

A construção utiliza:

- Codificação UTF-8.
- Prefixos de tamanho com inteiros sem sinal de 32 bits em big-endian.
- Ordenação determinística dos nomes dos componentes.
- Representação consistente da versão do envelope.
- Representação consistente do identificador externo da chave.

Alterações nos valores autenticados devem resultar em falha na validação criptográfica.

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
- Disponibilizar vetores de teste reproduzíveis.

Um algoritmo personalizado não deve ser considerado compatível apenas por produzir um envelope sintaticamente válido.

É necessário seguir o contrato de autenticação configurado e garantir interoperabilidade com as demais implementações.

A seleção de um algoritmo personalizado deve ser explícita na configuração local.

## 6. Autenticação e integridade

As mensagens protegidas devem utilizar mecanismos criptográficos de autenticação e integridade.

Não utilize um modo sem autenticação para proteger mensagens.

A configuração deve corresponder a uma estratégia efetivamente suportada pelo provedor utilizado.

A existência de um identificador de modo de autenticação na API não significa, isoladamente, que sua implementação esteja disponível.

Quando for necessário utilizar HMAC, devem ser utilizadas chaves separadas ou derivadas adequadamente, por exemplo, por meio de HKDF.

Não reutilize indiscriminadamente a mesma chave entre mecanismos criptográficos com finalidades diferentes.

## 7. Falhas criptográficas

Falhas durante criptografia, descriptografia ou autenticação devem resultar na rejeição da operação.

Em particular:

- Nonce inválido deve ser rejeitado.
- Chave incompatível deve ser rejeitada.
- Componentes obrigatórios ausentes devem ser rejeitados.
- Tag inválida deve resultar em falha de autenticação.
- Dados autenticados alterados devem resultar em falha de autenticação.
- Algoritmos incompatíveis não devem provocar fallback automático.

Os dados descriptografados somente devem ser utilizados depois da validação bem-sucedida da autenticação.

## 8. Considerações de segurança

- Utilize chaves geradas por mecanismos criptograficamente seguros.
- Proteja o material criptográfico contra acesso não autorizado.
- Implemente políticas de rotação e revogação.
- Evite reutilização de nonce sob a mesma chave.
- Não distribua segredos simétricos esperando que clientes não consigam extraí-los.
- Utilize HTTPS mesmo quando o conteúdo da aplicação estiver criptografado.
- Não considere criptografia uma substituição para autenticação e autorização.

## 9. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do envelope](envelope-format.md)
- [Gerenciamento de chaves](key-management.md)
- [Proteção contra replay](replay-protection.md)
- [Modelo de segurança](../architecture/security-model.md)