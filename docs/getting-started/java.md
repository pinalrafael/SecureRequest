
# Java

A implementação Java está planejada. Ela deverá reproduzir o contrato do protocolo e os vetores compartilhados, sem introduzir diferenças no formato do envelope, payload ou AAD.

Requisitos de interoperabilidade:
- UTF-8 para o envelope textual e JSON;
- componentes binários em Base64URL sem padding;
- algoritmo selecionado por configuração local;
- validação de `keyId`, timestamp e `requestId`;
- armazenamento atômico para replay protection.

Consulte a [especificação v1](../protocol/specification-v1.md). Este guia será ampliado quando a implementação Java estiver disponível.
