# Modelo de segurança

## 1. Objetivo

Este documento descreve as propriedades de segurança pretendidas pelo SecureRequest, os mecanismos utilizados para alcançá-las e as limitações que devem ser consideradas pelas aplicações que utilizam o protocolo.

O SecureRequest foi projetado para proteger mensagens trocadas entre aplicações, independentemente da linguagem de programação ou do framework HTTP utilizado.

A segurança depende da combinação entre criptografia, gerenciamento de chaves, validação temporal, proteção contra replay e controles implementados pela aplicação.

## 2. Proteções pretendidas

O SecureRequest busca oferecer:

- **Confidencialidade:** proteção do conteúdo criptografado contra leitura por terceiros sem acesso à chave.
- **Integridade criptográfica:** detecção de alterações nos dados protegidos.
- **Autenticidade criptográfica:** verificação de que os dados autenticados foram produzidos por alguém que possui o material criptográfico apropriado.
- **Validação temporal:** rejeição de mensagens fora dos limites de validade configurados.
- **Proteção contra replay:** rejeição de reutilização de `requestId`, desde que exista armazenamento atômico adequado ao ambiente de execução.
- **Seleção explícita de chave:** identificação da chave por meio de `keyId`, sem tentativa sequencial de chaves.

A autenticidade criptográfica não equivale à identidade de uma pessoa, usuário ou dispositivo. Ela demonstra apenas que a mensagem passou pela validação criptográfica correspondente à chave utilizada.

## 3. Limitações e responsabilidades

### 3.1. Transporte seguro

HTTPS continua obrigatório.

A criptografia do conteúdo da mensagem não substitui a proteção do canal de comunicação.

HTTPS também protege informações externas ao envelope, como cabeçalhos HTTP, dados de transporte e outros elementos da comunicação.

### 3.2. Proteção das chaves

Uma chave simétrica embutida em um cliente pode ser extraída.

Ofuscação, compilação e outras técnicas de dificultar engenharia reversa não transformam um segredo distribuído em um segredo confiável.

As aplicações devem considerar o risco de comprometimento das chaves e definir políticas de armazenamento, rotação, revogação e substituição.

### 3.3. Aplicações JavaScript

JavaScript executado no navegador não consegue proteger um segredo compartilhado contra o próprio usuário ou contra código executado no ambiente.

Portanto, não se deve considerar uma chave simétrica distribuída ao navegador como um segredo protegido.

A arquitetura de autenticação e gerenciamento de chaves deve considerar essa limitação.

### 3.4. Metadados do cliente

Metadados declarados pelo cliente não provam:

- Identidade do usuário.
- Integridade do dispositivo.
- Legitimidade da aplicação.
- Origem confiável da requisição.

Essas informações podem ser úteis para diagnóstico, rastreamento e compatibilidade, mas devem ser consideradas dados não confiáveis.

### 3.5. Replay e prioridade de envio

Replay protection impede a reutilização de um identificador já consumido.

Entretanto, não impede que alguém que capturou uma mensagem válida consiga submetê-la primeiro.

A proteção contra replay não comprova que a mensagem foi enviada pelo usuário ou dispositivo legítimo.

### 3.6. Responsabilidades da aplicação

Expiração, criptografia e replay protection não substituem:

- Autenticação.
- Autorização.
- Validação de entrada.
- Controle de acesso.
- Proteção contra abuso e automação maliciosa.
- Regras de negócio.
- Idempotência de operações.

Esses controles continuam sob responsabilidade da aplicação.

### 3.7. Falhas operacionais

Falhas no armazenamento de replay devem ser tratadas como falhas operacionais.

Quando a proteção contra replay é obrigatória, a aplicação não deve ignorar silenciosamente erros do armazenamento nem continuar o processamento como se a requisição tivesse sido validada.

A indisponibilidade do armazenamento deve resultar na interrupção segura da operação.

## 4. AES-256-GCM

O perfil AES-256-GCM utilizado pela implementação exige:

| Parâmetro | Requisito |
|---|---:|
| Chave | 32 bytes |
| Nonce | 12 bytes |
| Tag de autenticação | 16 bytes |

Esses requisitos pertencem ao algoritmo AES-256-GCM e não são limites universais para todos os provedores criptográficos.

### 4.1. Nonce

O nonce deve ser único para cada operação de criptografia realizada com a mesma chave.

A reutilização de nonce com AES-GCM pode comprometer gravemente a confidencialidade e a integridade das mensagens.

A implementação utiliza geração aleatória de nonce de 96 bits.

A geração aleatória reduz a probabilidade de colisões, mas não oferece uma garantia matemática de unicidade.

O gerenciamento de chaves deve considerar o volume de mensagens, a frequência de utilização e a política de rotação.

### 4.2. Tag de autenticação

A tag permite verificar a autenticidade e a integridade dos dados protegidos.

Uma falha na validação da tag deve resultar na rejeição da mensagem.

Os dados descriptografados não devem ser utilizados antes da conclusão bem-sucedida da autenticação.

## 5. Associated Authenticated Data (AAD)

Quando o perfil utiliza AAD, os campos externos definidos pelo protocolo devem ser autenticados por uma representação canônica idêntica em todas as linguagens.

A construção canônica utiliza:

- Codificação UTF-8.
- Prefixos de tamanho com inteiros sem sinal de 32 bits em big-endian.
- Ordenação determinística dos nomes dos componentes.
- Representação consistente da versão do envelope.
- Representação consistente do identificador externo da chave.

Os campos autenticados devem corresponder exatamente aos valores utilizados durante a criptografia.

Alterar `keyId`, versão ou nomes de componentes autenticados deve fazer a validação criptográfica falhar.

As implementações devem utilizar os mesmos vetores de teste para verificar a compatibilidade dos bytes de AAD.

## 6. Proteção contra replay

A proteção contra replay utiliza o `requestId` presente no payload.

O identificador deve ser consumido atomicamente durante o processamento da requisição.

O armazenamento deve garantir que duas operações concorrentes não consigam consumir com sucesso o mesmo identificador.

### 6.1. Armazenamento em memória

Quando `RequireReplayProtection` está habilitado e nenhum `IReplayProtectionStore` é fornecido, `SecureRequestProcessor` cria automaticamente uma instância de `InMemoryReplayProtectionStore`.

Essa implementação:

- Mantém os identificadores na memória do processo.
- Garante consumo atômico dentro de sua própria instância.
- Remove registros expirados.
- Não compartilha estado entre instâncias independentes.
- Não persiste registros após o encerramento do processo.

Para aplicações que utilizam esse armazenamento automático, recomenda-se compartilhar uma única instância de `SecureRequestProcessor` durante a execução da aplicação.

#### 6.1.1. Estruturas internas

A implementação utiliza duas estruturas sincronizadas:

- `Dictionary<Guid, DateTimeOffset>`: mantém os identificadores consumidos e seus respectivos prazos de expiração.
- `PriorityQueue<Guid, DateTimeOffset>`: organiza os identificadores pelo prazo de expiração, permitindo localizar a próxima entrada que precisa ser removida.

As operações sobre essas estruturas são protegidas por `Lock`, garantindo atomicidade entre a verificação, a inserção e a limpeza dos registros.

A limpeza consulta o elemento de menor prazo na fila e remove somente os registros cujo vencimento já foi atingido.

Essa estratégia evita percorrer todo o dicionário a cada nova requisição.

#### 6.1.2. Complexidade operacional

| Operação | Complexidade |
|---|---|
| Consultar identificador no dicionário | O(1) médio |
| Inserir identificador no dicionário | O(1) médio |
| Inserir prazo na fila | O(log n) |
| Consultar próximo vencimento | O(1) |
| Remover entrada vencida da fila | O(log n) |

Uma operação sem entradas expiradas apresenta custo médio de O(1) para consulta no dicionário e O(log n) para inserção na fila.

Quando existem entradas expiradas, o custo adicional de limpeza depende da quantidade de registros removidos.

A fila mantém uma referência adicional para cada identificador consumido, aumentando o consumo de memória em comparação com uma implementação que utiliza somente um dicionário.

#### 6.1.3. Limitações

- Protege apenas dentro do processo que mantém o armazenamento.
- Não compartilha registros entre servidores ou contêineres.
- Os registros são perdidos quando o processo é encerrado.
- Instâncias diferentes podem aceitar o mesmo `requestId`.
- Não oferece persistência nem coordenação distribuída.

Portanto, o armazenamento em memória é adequado apenas para cenários em que essas limitações sejam aceitáveis.

### 6.2. Armazenamento distribuído

Em implantação distribuída, todas as instâncias que aceitam as mesmas mensagens devem compartilhar o mesmo armazenamento.

Podem ser utilizados mecanismos como:

- Redis com operações atômicas de inserção e expiração.
- SQL Server com restrição de unicidade e tratamento adequado de concorrência.
- Outro mecanismo que garanta consumo atômico distribuído.

Um dicionário em memória não oferece proteção distribuída.

### 6.3. Expiração e idempotência

A expiração limita o período em que uma requisição pode ser aceita, mas não impede, isoladamente, sua reutilização durante esse período.

Replay protection também não substitui idempotência de operações de negócio.

A aplicação deve definir separadamente como tratar tentativas legítimas de repetição, falhas de comunicação e reenvios de operações.

### 6.4. Resultados de desempenho

A implementação com `PriorityQueue` foi comparada com uma versão anterior baseada exclusivamente em `Dictionary`, que realizava uma varredura completa dos registros a cada consumo.

Os benchmarks foram executados em Release, com 30 amostras por cenário e diferentes quantidades de registros previamente inseridos.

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

No cenário com 50.000 registros, a implementação de produção apresentou tempo mediano aproximadamente 171 vezes menor que a referência baseada em varredura completa.

Os resultados demonstram uma redução significativa no custo de inserção e limpeza de identificadores.

Esses valores representam medições de um ambiente específico de desenvolvimento e não garantem latência, throughput ou consumo de memória equivalentes em produção.

Os benchmarks são sequenciais e não substituem testes de carga concorrente ou avaliações de escalabilidade.

## 7. Gerenciamento de chaves

O SecureRequest utiliza identificadores explícitos para selecionar as chaves.

O `keyId` permite determinar qual chave deve ser utilizada durante a descriptografia.

A implementação não deve tentar sequencialmente todas as chaves disponíveis até encontrar uma que funcione.

As aplicações devem estabelecer políticas para:

- Geração segura de chaves.
- Armazenamento protegido.
- Distribuição controlada.
- Rotação periódica ou por necessidade.
- Revogação de chaves comprometidas.
- Período de validade.
- Separação de chaves entre ambientes e aplicações.

O identificador da chave não é um segredo e não substitui a proteção do material criptográfico.

## 8. Interoperabilidade e validação

Todas as implementações devem produzir resultados compatíveis para as mesmas entradas e configurações.

A validação cruzada deve considerar:

- Serialização JSON.
- Codificação UTF-8.
- Base64 e Base64URL.
- Estrutura e ordenação do envelope.
- Construção canônica de AAD.
- Geração e interpretação de nonce.
- Ciphertext.
- Tag de autenticação.
- Timestamps.
- Validação de validade.
- Consumo atômico de `requestId`.

Os testes de interoperabilidade devem verificar tanto os casos válidos quanto entradas inválidas, mensagens adulteradas, identificadores repetidos e configurações incompatíveis.

## 9. Estado de segurança do projeto

Este documento descreve o modelo de segurança pretendido para o SecureRequest.

O projeto ainda requer:

- Testes cruzados entre todas as implementações.
- Validação dos vetores criptográficos.
- Testes de concorrência e replay protection.
- Revisão dos mecanismos de gerenciamento de chaves.
- Revisão das implementações criptográficas.
- Auditoria independente de segurança.

Até que essas atividades sejam concluídas, não se deve considerar o protocolo auditado ou declarar garantias de segurança para produção com base apenas nesta documentação.

## 10. Referências relacionadas

- [Visão da arquitetura](overview.md)
- [Ciclo de vida e Dependency Injection](lifecycle-and-dependency-injection.md)
- [Referência da API .NET](dotnet-api-reference.md)
- [Especificação do protocolo v1](../protocol/specification-v1.md)
- [Criptografia](../protocol/encryption.md)
- [Gerenciamento de chaves](../protocol/key-management.md)
- [Proteção contra replay](../protocol/replay-protection.md)