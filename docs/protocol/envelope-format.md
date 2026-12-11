# Formato do envelope

## 1. Visão geral

O envelope SecureRequest representa a estrutura externa utilizada para transportar os dados criptografados.

Ele utiliza componentes identificados por nome, permitindo que diferentes provedores criptográficos utilizem conjuntos específicos de componentes.

A ordem dos componentes não possui significado semântico.

O identificador inicial do formato é `SR1`.

## 2. Formato textual

A representação textual segue a estrutura:

```text
SR1|KEY_ID|name=BASE64URL|name=BASE64URL|...
```

Exemplo utilizando AES-256-GCM:

```text
SR1|KEY_2026_01|ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

Quando há apenas uma chave configurada e a opção permite omitir o identificador externo:

```text
SR1||ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

O primeiro campo identifica a versão do formato.

O segundo campo contém o identificador externo da chave, podendo estar vazio quando sua omissão for permitida.

Os campos seguintes representam os componentes criptográficos.

## 3. Componentes AES-GCM

O perfil AES-256-GCM utiliza os seguintes componentes:

| Nome | Conteúdo |
|---|---|
| `ct` | Ciphertext. |
| `iv` | Nonce utilizado na operação. |
| `tag` | Tag de autenticação. |

Esses nomes correspondem ao perfil AES-GCM.

Provedores personalizados podem declarar outros componentes, respeitando a gramática do envelope e o contrato de criptografia configurado.

Os componentes obrigatórios devem corresponder exatamente aos declarados pelo algoritmo selecionado.

## 4. Codificação

O envelope utiliza duas etapas de codificação.

### 4.1. Componentes binários

Os bytes de cada componente são codificados individualmente em Base64URL sem padding.

A codificação Base64URL utiliza:

- Alfabeto URL-safe.
- Substituição de `+` por `-`.
- Substituição de `/` por `_`.
- Ausência de caracteres de padding `=`.

Os valores devem seguir a representação canônica sem padding.

### 4.2. Envelope completo

Depois que todos os componentes são representados textualmente, o envelope completo é convertido para UTF-8.

Os bytes UTF-8 resultantes são codificados utilizando Base64 padrão para transporte.

Essa codificação externa não deve ser confundida com a Base64URL utilizada nos componentes binários.

## 5. Identificadores e nomes

O identificador externo da chave e os nomes dos componentes devem utilizar exclusivamente caracteres ASCII correspondentes à expressão:

```text
[A-Za-z0-9._-]+
```

O identificador de formato inicial é:

```text
SR1
```

O `keyId` é um seletor público utilizado para identificar a chave criptográfica.

Ele não é um segredo e não substitui autenticação.

Quando houver múltiplas chaves configuradas, o identificador externo deve permitir selecionar a chave correta sem tentativa sequencial de descriptografia.

## 6. Regras de parsing

O parser deve validar a estrutura completa do envelope.

Regras obrigatórias:

- A versão do formato deve ser reconhecida.
- O campo externo de identificação da chave deve respeitar a gramática definida.
- Os nomes dos componentes devem respeitar a gramática definida.
- Componentes duplicados são inválidos.
- Componentes desconhecidos são rejeitados.
- Componentes obrigatórios devem corresponder exatamente aos declarados pelo algoritmo configurado.
- Valores Base64URL devem seguir a codificação canônica sem padding.
- A ordem dos componentes não altera a interpretação.
- Versões não suportadas devem ser rejeitadas.

A implementação não deve ignorar silenciosamente componentes inválidos ou desconhecidos.

## 7. Autenticação

Quando o perfil utiliza AAD, os seguintes elementos externos são incluídos na representação autenticada definida pelo protocolo:

- Versão do envelope.
- Identificador externo da chave.
- Nomes dos componentes.

A representação deve ser determinística e idêntica em todas as implementações.

Alterações nos campos autenticados devem resultar em falha de autenticação.

O AAD não é criptografado, mas sua integridade é protegida pelo mecanismo de autenticação do algoritmo.

A construção canônica completa está definida na [especificação v1](specification-v1.md).

## 8. Considerações de interoperabilidade

Todas as implementações devem produzir e interpretar envelopes de maneira compatível.

Os testes cruzados devem verificar:

- Codificação UTF-8.
- Base64 padrão externo.
- Base64URL sem padding.
- Identificadores de formato.
- Identificadores de chave.
- Nomes de componentes.
- Componentes duplicados.
- Componentes desconhecidos.
- Componentes obrigatórios ausentes.
- Valores codificados inválidos.
- Ordem variável dos componentes.
- Alterações nos campos autenticados.

Os vetores compartilhados devem ser utilizados para validar a compatibilidade entre .NET, Java, Objective-C, PHP e JavaScript.

## 9. Referências relacionadas

- [Especificação do protocolo v1](specification-v1.md)
- [Formato do payload](payload-format.md)
- [Criptografia](encryption.md)
- [Gerenciamento de chaves](key-management.md)
- [Proteção contra replay](replay-protection.md)
- [Modelo de segurança](../architecture/security-model.md)