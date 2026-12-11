
# Política de segurança

SecureRequest está em desenvolvimento. Não utilize o projeto em produção até que a especificação esteja estabilizada, as implementações tenham sido testadas e uma revisão de segurança adequada tenha sido concluída.

## Reporte de vulnerabilidades

Não publique detalhes exploráveis de uma vulnerabilidade antes de existir uma correção coordenada. Utilize um canal privado de contato com os mantenedores quando estiver disponível. Não inclua segredos, tokens ou dados pessoais no reporte.

## Princípios de segurança

- HTTPS deve ser utilizado em todas as comunicações.
- Nunca desabilite silenciosamente a autenticação criptográfica.
- Nunca registre chaves secretas, plaintext sensível ou tokens completos.
- Não armazene segredos de produção em arquivos versionados.
- Não trate `keyId` como segredo ou como prova de identidade.
- Não trate metadados fornecidos pelo cliente como identidade confiável.
- Utilize armazenamento atômico compartilhado para replay protection distribuída.
- Não reutilize nonce GCM com a mesma chave.
- Não considere uma chave embutida em um cliente JavaScript como segredo protegido.
- Não utilize criptografia como substituto de autenticação, autorização ou validação de entrada.

## Limitações conhecidas

Replay protection não impede que uma mensagem capturada seja enviada primeiro por um terceiro. Uma chave simétrica distribuída a um cliente pode ser extraída. O uso de um armazenamento em memória não protege múltiplas instâncias.

Consulte `docs/architecture/security-model.md` para o modelo de segurança.
