
# Criptografia

## Seleção do algoritmo

O algoritmo é selecionado exclusivamente pela configuração local das aplicações que utilizam SecureRequest. Seu identificador não é enviado no payload nem anunciado no envelope. As partes precisam ser configuradas com perfis compatíveis; não deve existir tentativa automática de algoritmos ou fallback silencioso.

## AES-256-GCM

AES-256-GCM é o perfil padrão definido para a implementação inicial.

Parâmetros exigidos:
- chave: 32 bytes;
- nonce: 12 bytes;
- tag: 16 bytes.

Esses tamanhos são requisitos do AES-256-GCM, não limites globais do protocolo. Cada provedor deve validar os requisitos do algoritmo que implementa.

## Nonce

Um nonce GCM não pode ser reutilizado com a mesma chave. A geração, estratégia de unicidade, limites de uso e rotação devem ser avaliados por implementação e ambiente. A geração aleatória reduz a probabilidade de colisão, mas não elimina a necessidade de política de uso e rotação.

## AAD

No perfil AES-GCM, os metadados externos definidos pelo protocolo são vinculados à operação por Additional Authenticated Data (AAD). O AAD não é criptografado, mas sua alteração invalida a autenticação.

A representação canônica deve ser idêntica em todas as linguagens. Consulte a [especificação v1](specification-v1.md).

## Algoritmos personalizados

A abstração permite provedores personalizados. Cada provedor deve declarar seus componentes e validar tamanhos e parâmetros próprios. Um algoritmo personalizado não deve ser considerado compatível apenas por produzir um envelope sintaticamente válido: deve seguir o contrato de autenticação configurado e possuir vetores de teste.

Não utilize um modo sem autenticação para proteger mensagens.
