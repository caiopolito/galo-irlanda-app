# 0029. Telefone com código do país, conferido por país

- Status: Aceito
- Data: 2026-12-04

## Contexto
O telefone era um texto livre (com "+353" sugerido, [ADR 0026](0026-contas-sem-pagamento.md)), aceito com qualquer quantidade razoável de dígitos. Entravam números incompletos e em formatos diferentes. A torcida tem telefones da Irlanda, do Brasil e de outros países.

## Decisão
- No site, o código do país é escolhido numa lista nativa, com bandeira em emoji e código (Irlanda, Brasil e Reino Unido no topo; Irlanda pré-selecionada), e o campo aceita só dígitos. No Windows, que não desenha bandeiras, aparecem as duas letras do país.
- O tamanho é conferido pelo país, no navegador (`libphonenumber-js`) e na API (`libphonenumber-csharp`), ambas portas da biblioteca do Google. Exige-se número **possível** (pelo tamanho), não "válido": faixas novas das operadoras não são recusadas.
- A API recebe com código do país e guarda em **E.164** (`+353851234567`).
- Sem verificação por SMS (continua o 0026).
- Números antigos ficam como estão até a pessoa salvar o perfil; sem "+", o site os lê como irlandeses.

## Consequências
- Duas dependências novas, que precisam de atualização de vez em quando para acompanhar mudanças de numeração; as versões das duas bibliotecas podem divergir em casos de borda (a API tem a palavra final).
- O pacote do site cresce com os metadados dos países.
