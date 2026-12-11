
# Proteção contra replay

Expiração sozinha não impede que uma mensagem válida seja reutilizada dentro de sua janela de validade.

## Identificador

Cada payload contém um `requestId` único. O destinatário utiliza esse identificador para detectar se a mesma mensagem já foi consumida.

## Armazenamento atômico

A operação de consumo deve ser atômica: para um mesmo `requestId`, apenas uma tentativa pode obter sucesso.

Em ambientes com múltiplas instâncias, o armazenamento deve ser compartilhado. Exemplos de estratégias:
- Redis com operação atômica de criação condicional e TTL;
- banco de dados com restrição única e expiração/limpeza apropriada.

Um dicionário em memória protege apenas dentro de um processo e não deve ser usado como proteção distribuída.

## Janela de validade

O registro deve permanecer armazenado até o fim da janela em que a mensagem ainda poderia ser aceita, considerando `RequestLifetime` e `AllowedClockSkew`.

O servidor calcula a validade com sua própria configuração. O cliente não escolhe livremente a expiração.

## Ordem de processamento

A referência do protocolo é:
1. validar a estrutura do envelope;
2. selecionar chave e algoritmo pela configuração;
3. descriptografar e autenticar;
4. validar payload, chave e timestamp;
5. realizar as verificações de autenticação/autorização exigidas pela aplicação;
6. consumir `requestId` atomicamente;
7. executar a operação.

A integração concreta deve garantir que a operação protegida só seja executada depois do consumo bem-sucedido.

## Corridas e idempotência

Replay protection não impede que um capturador envie uma mensagem válida antes do cliente original. Também não é uma política de retry. Idempotência, repetição segura de operações e correlação de respostas são responsabilidades distintas.
