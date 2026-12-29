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

**Lo que no detecta:** frases raras o mal escritas, y tratos al revés dichos sin un verbo claro
("te doy", "dame"…). El trato del popup siempre es el correcto.

## Frases de reserva

Hay 80 propias (10 personalidades × aceptar, rechazar, contraoferta y cierre × 2) y 22
genéricas para esas y el resto de situaciones. Se editan en el Inspector. Marcadores:
`{give}`, `{receive}`, `{counterGive}`, `{counterReceive}` y `{name}`. Un test comprueba que
todas pasan el `ReplyGuard`.

## Primera prueba con el modelo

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

## Prueba larga: 200 respuestas

Mismo trato, con el prompt definitivo y el guard de ese momento: 10 personalidades × 4 situaciones × 5
respuestas. El modelo contestó siempre, con una media de 12 s por frase (entre 9 y 32 s).

| Personalidad | Descartadas de 20 |
|---|---|
| La Diplomática | 4 (20 %) |
| La Mercader | 4 (20 %) |
| El Acaparador | 2 (10 %) |
| El Caminante | 2 (10 %) |
| La Ingeniera | 2 (10 %) |
| El Rencoroso | 2 (10 %) |
| La Conquistadora | 1 (5 %) |
| El Estratega | 1 (5 %) |
| El Prudente | 0 |
| El Embaucador | 0 |
| **Total** | **18 de 200 (9 %)** |

Ninguna pasa del 30 %, así que no se ha retocado ningún `.txt`. Por situación: 8 al rechazar, 4
al aceptar, 3 en contraofertas y 3 en cierres. Lo más repetido es pedir otra cantidad al
rechazar ("necesito al menos 3 trigos").

El porcentaje solo dice cuántas descarta el guard, no cuántas están bien. Leyéndolas a mano:

- **Descarta alguna correcta.** Por ejemplo, "Acepto el trato: 2 trigo por 1 mineral. […] la
  madera no me interesa" se lee como un rechazo, y "2 Trigos por 1 Mineral es la mejor inversión
  que he visto en mi vida" como un trato al revés. No es grave: se pide otra o sale una de reserva.
- **Se le escapan tratos al revés.** Al menos 3 de las 50 contraofertas, como "Te ofrezco 3 trigos
  a cambio de tu mineral, no me dejes menos", y alguna aceptación.
- **El Embaucador no tiene descartes, pero es el que peor se entiende**, y en un cierre llegó a
  decir que aceptaba.

## Prueba a ciegas

Hecha: enseñar frases a alguien y ver si adivina la personalidad.

## Guard corregido

Con lo anterior se cambió cómo el guard lee quién da qué (`DealDirection`) y se volvieron a pasar
**las mismas 200 respuestas**, sin generar otras:

- Ya no descarta las 4 correctas que descartaba, y ahora sí ve las 3 contraofertas al revés.
- Descarta 26 de 200 (13 %): 12 más, que dicen el trato al revés, y 4 menos.
- La Mercader es la que más tiene, 6 de 20 (30 %, justo en el límite). Después, La Conquistadora y
  La Diplomática, con 4 (20 %).

Las reglas se ajustaron mirando estas frases, así que con frases nuevas puede acertar algo menos.

### Precios inventados sin nombrar el recurso

Al rechazar, el modelo a veces pide una cifra que no sale de ningún sitio: "necesito al menos
tres", "ofrece al menos 4". Ahora el guard también las descarta, pero no toca otras cifras ("sin
pensarlo dos veces", "si sale un 7").

- Con las mismas 200 respuestas descarta 31 (16 %): 5 más, todas de este tipo.
- La Mercader sube a 8 de 20 (40 %) y **pasa del límite del 30 %**: casi siempre que rechaza pone un
  precio. En el juego se pide otra frase o sale una de reserva.
- Pedirle en el prompt que no diga cuántas cartas quiere no lo arregló: descartadas 8 de 13 frases
  nuevas de La Mercader, El Acaparador y La Diplomática, frente a 11 de 15 antes. No se ha cambiado.
