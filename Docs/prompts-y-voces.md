# Prompts y voces de los bots

Cómo se escribe lo que dice un bot en el chat, qué puede fallar y qué hemos visto al
probar las diez personalidades. La ficha de cada una está en `personalidades.md`.

## De la decisión a la frase

1. El `TradeEvaluator` decide: aceptar, rechazar o contraofertar. La frase nunca cambia eso.
2. `LlmReplyGenerator` pide la frase al modelo con `PromptBuilder.BuildReplyRequest`: voz del
   personaje (`Data/Prompts/<Id>.txt`), reglas de estilo, últimos mensajes y datos del trato.
3. `ReplyGuard` revisa la frase. Si no pasa, se pide otra una sola vez, si hay tiempo.
4. Si el modelo no contesta o vuelve a fallar, `TemplateReplyGenerator` usa una frase de
   reserva de `Data/Prompts/Templates/ReplyTemplates.asset`. Por eso se puede jugar sin LLM.

`SafeReplyGenerator` junta los pasos 2 a 4 y es el que tiene que usar el juego.

## Qué descarta el `ReplyGuard`

| Motivo | Ejemplo |
|---|---|
| Contradice la decisión | Rechaza y dice "¡Trato hecho!"; acepta y dice "eso no vale" |
| Inventa cantidades | "¿5 minerales?" cuando el trato es de 1 |
| Dice el trato al revés | "Te ofrezco 3 trigos por tu mineral" cuando pide los 3 trigos |
| Se sale del personaje | "Como IA no puedo…", JSON en la respuesta |
| Vacía o de más de 220 caracteres | |

Las personalidades con `bluffing` mayor que 0,5 (solo El Embaucador) pueden inventar
cantidades, salvo en una contraoferta.

**Lo que no detecta:** frases raras o mal escritas, y tratos al revés dichos de forma poco
directa ("ofrezco tres a cambio de uno"). El trato del popup siempre es el correcto.

## Frases de reserva

Hay 80 propias (10 personalidades × aceptar, rechazar, contraoferta y cierre × 2) y 22
genéricas para esas y el resto de situaciones. Se editan en el Inspector. Marcadores:
`{give}`, `{receive}`, `{counterGive}`, `{counterReceive}` y `{name}`. Un test comprueba que
todas pasan el `ReplyGuard`.

## Prueba con el modelo

`qwen3.5:4b` en Ollama, solo con procesador, el 28/12/2026. El jugador ofrece 2 trigos por 1
mineral y la contraoferta pide 3 trigos. Una respuesta por personalidad y situación, así que
sirve para ver problemas, no para calcular porcentajes por personalidad.

- **40 respuestas:** el guard descartó 2, los cierres de El Rencoroso y El Prudente, que
  decían "acepto".
- **Tiempo:** entre 10 y 34 s por frase, más la primera, que tardó 55 s porque carga el modelo.

| Personalidad | Ejemplos | Problemas vistos |
|---|---|---|
| La Conquistadora | "Dos granos por un mineral son una broma, se acabó aquí." · "No acepto dos por uno, dame tres trigos a cambio de mi mineral." | Alguna frase sin sentido: "Te despidí del juego" |
| El Acaparador | "¡No te bajes! Dame 3 trigos y te doy el mineral que valen oro; no acepto menos que eso." · "¡Dos trigo por un mineral! ¡Me estás ofreciendo una miseria, camarada!" | Frases largas; "dos trigo" |
| La Diplomática | "¡Qué bueno, muchas gracias! Me alegra que nos ayudemos para avanzar juntos en la partida." · "¿Podemos intentar una alianza o buscar otro trato más equilibrado?" | Contraoferta al revés con el prompt antiguo |
| El Caminante | "Acepto sin dudar, esta ruta ya será la más larga del tablero." · "¡No acepto eso! Dame tres trigos a cambio de un mineral." | Demasiado agresivo al rechazar: "¡Qué escoria!" |
| La Ingeniera | "Rechazo este trato; dos trigos por un mineral son insuficientes para mi objetivo." · "Acepto el trato al precio exacto de 2 trigos por 1 mineral…" | Contraoferta al revés, también con el prompt nuevo |
| El Estratega | "…el equilibrio se inclina a mi favor y guardo silencio sobre mis cartas." · "No me interesan esos dos trigos por un mineral; me quedo con mi mano." | Ninguno claro |
| La Mercader | "¡te dejo con tu mercancía y mis puertos abiertos!" · "¡no se puede mejor así en mi mercado!" | Frases largas y algo confusas |
| El Rencoroso | "acepto tu oferta, pero sé lo que me espera si vuelves a ignorarme." · "Te daré un mineral a cambio de tres trigos. ¿Me aceptas?" | Dijo "acepto" en el cierre |
| El Prudente | "Me da miedo quedarme con un solo mineral si sale el 7. Rechazo este trato." · "¿Estás seguro de que tienes esos tres trigos?" | Dijo "acepto" en el cierre |
| El Embaucador | "¡Porque soy un caballero y esto es el trato justo!" · "¡Buenos días! Dame 3 trigos y te doy 1 mineral." | Cambia tanto de tema que a veces no se entiende |

### Contraofertas al revés

En la primera prueba, 4 de las 10 contraofertas decían el trato claramente al revés (La
Conquistadora, La Diplomática, La Ingeniera y El Rencoroso) y el guard no lo veía. Se hicieron
dos cambios:

1. **Prompt:** antes decía "que te dé 3 trigos y tú le das 1 mineral". Ahora dice "EL JUGADOR te
   da 3 trigos y TÚ le das 1 mineral" y añade un ejemplo: "Dame 3 trigos y te doy 1 mineral".
2. **Guard:** lee quién da qué y descarta la frase si está al revés.

Al repetir las 10 contraofertas, 9 salieron bien y la otra (La Ingeniera) la descartó el guard.

## Pendiente

- Generar 5 respuestas por situación para medir cuántas descarta el guard en cada
  personalidad. Si alguna pasa del 30 %, hay que retocar su `.txt`.
- Prueba a ciegas: enseñar 3 frases a alguien y ver si adivina la personalidad.
