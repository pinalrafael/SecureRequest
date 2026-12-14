# Proteção contra replay

## 1. Visão geral

A proteção contra replay impede que uma mensagem válida seja processada mais de uma vez pelo mesmo sistema de proteção.

A expiração sozinha não impede que uma mensagem válida seja reutilizada dentro de sua janela de validade.

Por esse motivo, o protocolo utiliza um identificador único por requisição e um mecanismo de armazenamento capaz de controlar atomicamente seu consumo.

## 2. Identificador da requisição

Cada payload contém um `requestId` único, representado por um UUID.

O destinatário utiliza esse identificador para verificar se a requisição já foi consumida.

O identificador deve permanecer associado à mesma mensagem durante todo o processamento.

Uma nova operação lógica deve utilizar um novo `requestId`, mesmo quando possuir dados iguais aos de uma requisição anterior.

## 3. Armazenamento atômico

A operação de consumo deve ser atômica.

Para um mesmo `requestId`, apenas uma tentativa pode obter sucesso, mesmo quando várias instâncias tentam processar a mensagem simultaneamente.

A interface .NET responsável por esse contrato é:

```csharp
public interface IReplayProtectionStore
{
    ValueTask<bool> TryConsumeAsync(
        Guid requestId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
```

O método deve retornar:

- `true`: o identificador foi consumido com sucesso.
- `false`: o identificador já havia sido consumido e continua registrado, ou sua data de expiração já foi atingida.

O armazenamento deve garantir que operações concorrentes não consigam consumir o mesmo identificador mais de uma vez.

### 3.1. Armazenamento em memória

A implementação `InMemoryReplayProtectionStore` mantém os identificadores no processo atual.

Quando `RequireReplayProtection` está habilitado e nenhum armazenamento externo é fornecido ao `SecureRequestProcessor`, uma instância dessa implementação é criada automaticamente.

A implementação utiliza duas estruturas sincronizadas:

- `Dictionary<Guid, DateTimeOffset>`: mantém os identificadores consumidos e seus respectivos prazos de expiração.
- `PriorityQueue<Guid, DateTimeOffset>`: mantém os identificadores organizados pelo prazo de expiração, permitindo localizar rapidamente a próxima entrada que precisa ser removida.

As operações sobre essas estruturas são protegidas por `Lock`, garantindo que inserções, verificações e remoções sejam realizadas atomicamente.

A limpeza de entradas expiradas consulta o elemento de menor prazo na fila e remove somente os registros cujo vencimento já foi atingido.

Isso evita percorrer todo o dicionário a cada nova requisição.

**Complexidade operacional:**

| Operação | Complexidade |
|---|---|
| Verificar identificador no dicionário | O(1) médio |
| Inserir identificador no dicionário | O(1) médio |
| Inserir prazo na fila de prioridade | O(log n) |
| Consultar próximo vencimento | O(1) |
| Remover entrada vencida da fila | O(log n) |

Uma operação sem entradas expiradas apresenta custo médio de O(1) para consulta no dicionário e O(log n) para inserção na fila.

Quando existem entradas expiradas, a limpeza é proporcional à quantidade de registros removidos.

**Limitações:**

- Protege apenas dentro do processo que mantém o armazenamento.
- Não compartilha registros entre servidores ou contêineres.
- Os registros são perdidos quando o processo é encerrado.
- Instâncias diferentes podem aceitar o mesmo `requestId`.
- A estrutura mantém informações tanto no dicionário quanto na fila, consumindo memória adicional.

Portanto, o armazenamento em memória é adequado apenas para cenários em que essas limitações sejam aceitáveis.

### 3.2. Armazenamento distribuído

Em ambientes com múltiplas instâncias, o armazenamento deve ser compartilhado.

Exemplos de estratégias:

- Redis utilizando operação atômica de criação condicional com TTL.
- Banco de dados utilizando restrição única e expiração ou limpeza apropriada dos registros.

A implementação distribuída deve garantir atomicidade entre todas as instâncias.

Apenas compartilhar uma tabela ou estrutura de dados não é suficiente: a operação de consumo precisa impedir duplicidade sob concorrência.

### 3.3. Desempenho da implementação em memória

A implementação com `PriorityQueue` foi comparada com uma versão anterior baseada exclusivamente em `Dictionary`, que realizava uma varredura completa dos registros a cada consumo.

Os benchmarks foram executados em Release, com 30 amostras por cenário, utilizando diferentes quantidades de registros previamente inseridos.

Resultados observados:

| Entradas | Dictionary | PriorityQueue | Produção |
|---:|---:|---:|---:|
| 1.000 | 0,0502 ms | 0,0026 ms | 0,0034 ms |
| 10.000 | 0,1505 ms | 0,0039 ms | 0,0032 ms |
| 50.000 | 0,5483 ms | 0,0045 ms | 0,0032 ms |

Alocação observada por operação:

| Implementação | Alocação |
|---|---:|
| Dictionary | 360 bytes |
| PriorityQueue | 40 bytes |
| Produção | 40 bytes |

Os resultados demonstram uma redução significativa no custo da limpeza e inserção de novos identificadores.

Esses valores são medições de um ambiente específico de desenvolvimento e não representam garantias de latência, throughput ou consumo de memória em produção.

Os benchmarks são sequenciais e não substituem testes de carga concorrente.

## 4. Janela de validade

O registro de replay deve permanecer armazenado até o fim da janela em que a mensagem ainda poderia ser aceita.

O cálculo deve considerar:

- `RequestLifetime`.
- `AllowedClockSkew`.
- `CreatedAt` do payload.
- O horário utilizado pelo servidor para validação.

O servidor calcula a validade com sua própria configuração. O cliente não escolhe livremente a expiração.

O valor `expiresAt` recebido por `TryConsumeAsync` representa o limite até o qual o identificador precisa permanecer protegido contra reutilização.

O armazenamento pode remover registros expirados após esse limite, desde que não exista possibilidade de a mensagem correspondente voltar a ser aceita.

A política de expiração deve ser consistente entre todas as instâncias.

## 5. Ordem de processamento

A sequência de referência do processamento é:

1. Validar a estrutura do envelope.
2. Selecionar a chave e o algoritmo pela configuração local.
3. Descriptografar e autenticar o conteúdo.
4. Validar o payload, a correspondência do identificador da chave e o timestamp.
5. Consumir o `requestId` atomicamente.
6. Retornar o resultado de descriptografia à aplicação.
7. Executar as verificações de autorização e a operação de negócio conforme as regras da aplicação.

A operação de negócio só deve ser executada depois que o consumo do identificador retornar sucesso.

Se o identificador já tiver sido consumido, a requisição deve ser rejeitada como replay.

A validação criptográfica e a validação do payload devem ocorrer antes do consumo, evitando que mensagens inválidas ocupem registros de replay.

A autorização de negócio continua sendo responsabilidade da aplicação. O consumo do identificador não representa autorização para executar a operação solicitada.

## 6. Falhas e concorrência

O armazenamento deve preservar a garantia de consumo único mesmo sob concorrência.

Se duas requisições com o mesmo `requestId` forem processadas simultaneamente:

- Apenas uma pode consumir o identificador.
- A outra deve ser rejeitada como replay.
- A operação protegida não deve ser executada pela tentativa rejeitada.

Falhas de comunicação ou indisponibilidade do armazenamento não devem ser interpretadas como consumo bem-sucedido.

Quando a proteção contra replay é obrigatória, falhas no armazenamento devem impedir a execução da operação protegida.

## 7. Corridas e limite da proteção

Replay protection não impede que um capturador envie uma mensagem válida antes do cliente original.

Se a mensagem ainda não tiver sido consumida, a primeira tentativa válida pode obter sucesso.

A proteção garante consumo único, mas não comprova quem iniciou a requisição nem garante que o cliente original tenha sido o primeiro a enviá-la.

Autenticação de cliente, identidade individual e autorização continuam sendo responsabilidades adicionais da aplicação.

## 8. Idempotência e retries

Proteção contra replay não é uma política de retry.

Os mecanismos possuem objetivos diferentes:

| Mecanismo | Responsabilidade |
|---|---|
| Replay protection | Impedir o processamento repetido do mesmo `requestId`. |
| Idempotência | Evitar efeitos duplicados de operações equivalentes. |
| Retry | Definir como uma operação pode ser tentada novamente após falhas. |
| Correlação | Relacionar requisições e respostas. |

Uma mensagem cujo identificador já foi consumido não deve ser reutilizada simplesmente porque o cliente não recebeu a resposta.

Se uma operação precisar ser repetida, a aplicação deve definir uma estratégia própria, considerando novos identificadores, chaves de idempotência e o estado da operação anterior.

## 9. Consistência com Dependency Injection

A instância do armazenamento deve acompanhar o ciclo de vida do processador.

Quando o armazenamento automático em memória é utilizado, recomenda-se registrar o `SecureRequestProcessor` como Singleton para compartilhar o mesmo estado dentro do processo.

Em ambientes distribuídos, deve ser injetada uma implementação compartilhada de `IReplayProtectionStore`.

A proteção distribuída depende da atomicidade do armazenamento externo, não apenas do ciclo de vida do processador.

Consulte [Ciclo de vida e Dependency Injection](../architecture/lifecycle-and-dependency-injection.md) para detalhes.

## 10. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do payload](payload-format.md)
- [Formato do envelope](envelope-format.md)
- [Gerenciamento de chaves](key-management.md)
- [Modelo de segurança](../architecture/security-model.md)
- [Ciclo de vida e Dependency Injection](../architecture/lifecycle-and-dependency-injection.md)