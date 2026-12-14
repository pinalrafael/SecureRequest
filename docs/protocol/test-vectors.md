# SecureRequest — Vetores oficiais de teste

## 1. Objetivo

Este documento define vetores determinísticos para validar a interoperabilidade entre as implementações do SecureRequest.

Todas as linguagens devem produzir e interpretar os mesmos resultados para as mesmas entradas.

Os vetores são destinados exclusivamente a testes automatizados. As chaves e os nonces apresentados aqui não devem ser utilizados em aplicações reais.

## 2. Perfil criptográfico

O primeiro vetor utiliza:

| Parâmetro | Valor |
|---|---|
| Protocolo | SecureRequest V1 |
| Envelope | SR1 |
| Algoritmo | AES-256-GCM |
| Autenticação | AAD |
| Chave | 32 bytes |
| Nonce | 12 bytes |
| Authentication tag | 16 bytes |
| Codificação textual | UTF-8 |
| Codificação dos componentes | Base64URL sem padding |
| Transporte | Base64 padrão |

## 3. Entradas do vetor

### 3.1 Chave

Representação hexadecimal:

```text
000102030405060708090a0b0c0d0e0f
101112131415161718191a1b1c1d1e1f
```

Tamanho: 32 bytes.

### 3.2 Nonce

Representação hexadecimal:

```text
000102030405060708090a0b
```

Tamanho: 12 bytes.

### 3.3 Identificador da chave

```text
TEST_KEY_01
```

### 3.4 Plaintext

Conteúdo JSON exato:

```json
{"message":"SecureRequest V1","value":123}
```

Codificação UTF-8, sem BOM e sem espaços adicionais.

Representação hexadecimal:

```text
7b226d657373616765223a2253656375726552657175657374205631222c2276616c7565223a3132337d
```

Tamanho: 42 bytes.

## 4. Geração do AAD

O AAD utiliza os seguintes valores:

| Campo | Valor |
|---|---|
| formatVersion | `SR1` |
| keyId | `TEST_KEY_01` |
| componentNames | `ct`, `iv`, `tag` |

Os nomes dos componentes devem ser ordenados ordinalmente.

A codificação utiliza:

- Comprimento como uint32 big-endian.
- Conteúdo textual em UTF-8.
- Quantidade de componentes como uint32 big-endian.

### AAD resultante

Representação hexadecimal:

```text
00000003535231
0000000b544553545f4b45595f3031
00000003
000000026374
000000026976
00000003746167
```

Representação hexadecimal contínua:

```text
000000035352310000000b544553545f4b45595f30310000000300000002637400000002697600000003746167
```

Tamanho: 45 bytes.

## 5. Resultado AES-256-GCM

Utilizando as entradas anteriores e o AAD especificado, o resultado esperado é:

### Ciphertext

Hexadecimal:

```text
3c20bb7eb696a37ce863ada9e28c1b18
f1b3d551810e3a0f4c47b3b43f4522c4
607cdb998dfb23aa47d9
```

Base64URL sem padding:

```text
PCC7fraWo3zoY62p4owbGPGz1VGBDjoPTEeztD9FIsRgfNuZjfsjqkfZ
```

Tamanho: 42 bytes.

### Nonce

Base64URL sem padding:

```text
AAECAwQFBgcICQoL
```

### Authentication tag

Hexadecimal:

```text
879a694bc0a6a56eafa7bd3cb84104b9
```

Base64URL sem padding:

```text
h5ppS8CmpW6vp708uEEEuQ
```

Tamanho: 16 bytes.

## 6. Envelope SR1

A representação lógica esperada é:

```text
SR1|TEST_KEY_01|ct=PCC7fraWo3zoY62p4owbGPGz1VGBDjoPTEeztD9FIsRgfNuZjfsjqkfZ|iv=AAECAwQFBgcICQoL|tag=h5ppS8CmpW6vp708uEEEuQ
```

A ordem dos componentes na representação serializada é ordinal.

### Representação de transporte

O envelope lógico deve ser convertido para UTF-8 e, em seguida, codificado utilizando Base64 padrão.

Resultado esperado:

```text
U1IxfFRFU1RfS0VZXzAxfGN0PVBDQzdmcmFXbzN6b1k2MnA0b3diR1BHejFWR0JEam9QVEVlenREOUZJc1JnZk51Wmpmc2pxa2ZafGl2PUFBRUNBd1FGQmdjSUNRb0x8dGFnPWg1cHBTOENtcFc2dnA3MDh1RUVFdVE=
```

O resultado deve ser idêntico em todas as implementações.

## 7. Testes obrigatórios de conformidade

Cada implementação deve executar pelo menos os seguintes testes.

### 7.1 Criptografia

- Utilizar a chave, nonce, plaintext e AAD definidos neste documento.
- Produzir o ciphertext esperado.
- Produzir a tag esperada.
- Produzir os componentes com os nomes corretos.
- Produzir o envelope lógico esperado.
- Produzir a representação de transporte esperada.

### 7.2 Descriptografia

- Receber os componentes do vetor.
- Descriptografar utilizando a chave e o AAD definidos.
- Comparar o resultado byte a byte com o plaintext original.
- Confirmar que o JSON resultante corresponde ao conteúdo esperado.

### 7.3 Serialização do envelope

- Serializar os componentes em ordem ordinal.
- Desserializar o envelope de transporte.
- Confirmar a versão `SR1`.
- Confirmar o identificador `TEST_KEY_01`.
- Confirmar os três componentes.
- Confirmar que os bytes de cada componente correspondem aos valores esperados.

### 7.4 Testes negativos

Cada implementação também deve rejeitar:

- Ciphertext alterado.
- Nonce alterado.
- Tag alterada.
- Chave incorreta.
- AAD incorreto.
- Componente obrigatório ausente.
- Componente desconhecido.
- Componentes duplicados.
- Base64 inválido.
- Base64URL inválido.
- Versão de envelope não suportada.

Falhas de autenticação não podem resultar na entrega de plaintext.

## 8. Testes cruzados

Depois que as bibliotecas estiverem implementadas, os vetores devem ser utilizados para validar a comunicação entre elas.

Exemplos:

| Origem | Destino | Operação |
|---|---|---|
| .NET | Java | Descriptografia |
| Java | .NET | Descriptografia |
| .NET | JavaScript | Descriptografia |
| JavaScript | .NET | Descriptografia |
| .NET | PHP | Descriptografia |
| PHP | .NET | Descriptografia |
| .NET | Objective-C | Descriptografia |
| Objective-C | .NET | Descriptografia |

Os testes devem comparar os bytes e os resultados, não apenas verificar se a operação retornou sucesso.

## 9. Regras de segurança dos vetores

Os valores fixos deste documento são exclusivamente para testes de conformidade.

Nunca utilizar em produção:

- A chave de teste.
- O nonce de teste.
- Ciphertext ou tag de teste como dados reais.
- Valores determinísticos de nonce para operações criptográficas reais.

Em produção, cada operação AES-GCM deve utilizar um nonce adequado e único para a respectiva chave, seguindo uma política de utilização e rotação.

## 10. Status

- [x] Vetor determinístico AES-256-GCM.
- [x] Representação canônica do AAD.
- [x] Ciphertext e authentication tag de referência.
- [x] Envelope SR1 de referência.
- [x] Representação Base64 de transporte.
- [ ] Vetores adicionais para envelope sem identificador externo de chave.
- [ ] Vetores adicionais para outros cenários de payload.
- [ ] Testes automatizados de conformidade no projeto .NET.
- [ ] Integração dos vetores nas implementações Java, JavaScript, PHP e Objective-C.
- [ ] Testes cruzados entre todas as implementações.