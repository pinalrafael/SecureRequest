
# Changelog

Alterações relevantes do SecureRequest serão registradas neste arquivo.

## Unreleased

### Definido
- Organização do repositório com `src/`, `tests/`, `examples/` e `docs/`.
- Remoção conceitual da pasta `implementations`; cada implementação pertence a `src/`.
- Envelope com componentes identificados por nome.
- Identificação do algoritmo mantida na configuração local, sem campo de algoritmo no payload ou envelope.
- Payload com versão, `requestId`, `keyId`, `createdAt`, `data` e metadados opcionais.
- API .NET centralizada em um único `SecureRequestProcessor` e um único `SecureRequestOptions`.
- Operações genéricas `EncryptAsync` e `DecryptAsync`.
- AES-256-GCM como algoritmo padrão planejado para o perfil inicial.
- Proteção contra replay por meio de `IReplayProtectionStore`.

### Documentação
- Atualização da documentação geral e dos guias .NET.
- Inclusão da documentação do exemplo Console .NET.
- Alinhamento das páginas de protocolo, segurança, testes e contribuição com as decisões atuais.

### Pendente
- Finalização e revisão da implementação .NET.
- Congelamento formal da especificação interoperável e publicação de vetores de teste.
- Implementações Java, Objective-C, PHP e JavaScript.
- Testes de interoperabilidade entre linguagens.
