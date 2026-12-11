
# Modelo de segurança

## Proteções pretendidas

- Confidencialidade do conteúdo protegido.
- Integridade e autenticidade criptográfica dos dados protegidos e dos metadados incluídos na autenticação.
- Validação temporal das mensagens.
- Rejeição de reutilização de `requestId`, desde que exista armazenamento atômico compartilhado quando necessário.
- Seleção explícita de chave por identificador, sem tentativa sequencial de chaves.

## Limitações e responsabilidades

- HTTPS continua obrigatório.
- Uma chave simétrica embutida em um cliente pode ser extraída. Ofuscação não transforma um segredo distribuído em segredo confiável.
- JavaScript executado no navegador não consegue proteger um segredo compartilhado contra o próprio usuário ou contra código executado no ambiente.
- Metadados declarados pelo cliente não provam identidade, integridade ou legitimidade do dispositivo.
- Replay protection não impede que quem capturou uma mensagem válida consiga submetê-la primeiro.
- Expiração, criptografia e replay protection não substituem autenticação, autorização, validação de entrada ou controles de negócio.
- Falhas no armazenamento de replay devem ser tratadas como falhas operacionais; não se deve ignorá-las silenciosamente.

## AES-256-GCM

O perfil AES-256-GCM exige:
- chave de 32 bytes;
- nonce de 12 bytes;
- tag de autenticação de 16 bytes.

Esses requisitos pertencem ao algoritmo, não são limites universais para todos os provedores. Nonces não podem se repetir sob a mesma chave.

## AAD

Quando o perfil utiliza AAD, os campos externos definidos pelo protocolo devem ser autenticados por uma representação canônica idêntica em todas as linguagens. Alterar `keyId`, versão ou nomes de componentes autenticados deve fazer a validação criptográfica falhar.

## Proteção contra replay

O `requestId` deve ser consumido atomicamente. Em implantação distribuída, todas as instâncias que aceitam as mesmas mensagens devem compartilhar o mesmo armazenamento. Um dicionário em memória não oferece proteção distribuída.

## Estado

Este documento descreve o modelo pretendido. O projeto ainda requer testes cruzados, revisão de implementação e auditoria independente antes de qualquer declaração de segurança para produção.
