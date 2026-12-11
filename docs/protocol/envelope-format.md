
# Formato do envelope

O envelope utiliza componentes identificados por nome. A ordem dos componentes não possui significado semântico.

## Formato textual

```text
SR1|KEY_2026_01|ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

Quando há apenas uma chave configurada e a opção permite omitir o identificador externo:

```text
SR1||ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

O texto do envelope é codificado em UTF-8 e, em seguida, convertido para Base64 padrão para transporte.

## Componentes AES-GCM

- `ct`: ciphertext.
- `iv`: nonce.
- `tag`: tag de autenticação.

Esses nomes correspondem ao perfil AES-GCM. Provedores personalizados podem declarar outros componentes, respeitando a gramática do envelope.

## Codificação

- Os bytes de cada componente são codificados em Base64URL sem padding.
- O envelope completo usa Base64 padrão sobre os bytes UTF-8 do texto.
- O identificador de formato inicial é `SR1`.
- `keyId` é um seletor público, não um segredo.
- Nomes de componentes e identificadores usam caracteres ASCII alfanuméricos, ponto, sublinhado ou hífen (`[A-Za-z0-9._-]+`).

## Validação

- Componentes duplicados são inválidos.
- Componentes desconhecidos são rejeitados.
- Componentes obrigatórios devem corresponder exatamente aos declarados pelo algoritmo configurado.
- Valores Base64URL devem seguir a codificação canônica sem padding.
- A ordem dos componentes não altera a interpretação.
- Versões não suportadas devem ser rejeitadas.

## Autenticação

Quando o perfil usa AAD, a versão do envelope, o identificador externo da chave e os nomes dos componentes são incluídos na representação autenticada definida pelo protocolo. Alterações nesses campos devem ser detectadas.

Consulte a [especificação v1](specification-v1.md) para o contrato completo.
