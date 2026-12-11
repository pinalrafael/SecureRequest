
# Vetores de teste

Os vetores são a referência objetiva para validar implementações e interoperabilidade.

## Requisitos

Cada vetor deve conter, quando aplicável:
- identificador e versão do vetor;
- versão do protocolo;
- perfil criptográfico selecionado;
- chave fictícia;
- `keyId`;
- payload JSON e bytes UTF-8;
- nonce;
- AAD exato em hexadecimal;
- ciphertext;
- tag;
- envelope textual;
- envelope Base64 transportado;
- resultado esperado.

## Reprodutibilidade

Os vetores devem usar somente chaves e dados fictícios. Para algoritmos com nonce aleatório, os vetores de conformidade devem permitir controlar o nonce no ambiente de teste ou utilizar valores de referência previamente gerados.

## Uso

Cada implementação deve testar:
1. produção de saída compatível com o vetor;
2. consumo de mensagens válidas do vetor;
3. rejeição de vetores negativos;
4. rejeição de alterações em campos autenticados.

Não declare interoperabilidade com base apenas em testes de ida e volta dentro da mesma implementação.
