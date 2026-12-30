"""Writes data/dataset.csv: made-up player sentences with their intent."""
import csv
import random
from pathlib import Path

PER_LABEL = 2500
RESOURCES = ["madera", "maderas", "leña", "tronco", "ladrillo", "ladrillos", "arcilla", "barro", "lana", "oveja",
             "ovejas", "trigo", "trigos", "cereal", "mineral", "minerales", "piedra", "roca"]
NUMBERS = ["1", "2", "3", "4", "un", "una", "dos", "tres", "cuatro", "un par de", "dos de", "tres de", ""]

# {a} and {b} are resources, {n} and {m} are numbers, {give}, {ask}... are the lists below.
PARTS = {
    "give": ["te doy", "te ofrezco", "te cambio", "te paso", "te daría", "te vendo", "yo pongo", "te dejo", "puedo darte"],
    "ask": ["dame", "me das", "necesito", "quiero", "me pasas", "me vendes", "me falta", "me vendría bien", "busco", "me darías"],
    "hey": ["oye", "mira", "a ver", "hola", "venga", "eh", "escucha", "bueno"],
    "yes": ["vale", "acepto", "sí", "ok", "de acuerdo", "perfecto", "genial", "venga", "hecho", "claro", "dale", "bien", "me parece bien",
            "trato hecho", "trato cerrado", "me vale", "me gusta", "estupendo"],
    "no": ["no", "no gracias", "paso", "ni hablar", "ni de broma", "ni loco", "ni loca", "qué va", "nada de eso", "no acepto", "rechazo",
           "no me interesa", "mejor no", "imposible", "no quiero"],
    "why_no": ["es muy caro", "es un robo", "salgo perdiendo", "no me conviene", "no me renta", "es poco", "pides demasiado",
               "no me hace falta", "no lo veo", "es injusto", "me lo guardo"],
    "off": ["la capital de Italia", "la receta de la tortilla", "el tiempo de mañana", "el fútbol", "mi perro", "la película",
            "el examen", "la pantalla", "el ratón", "el sonido", "el menú"],
    "build": ["la carretera", "la ciudad", "el poblado", "el asentamiento", "una carta de desarrollo", "construir", "un puerto"],
    "all": ["alguien", "quién", "alguno", "chicos, alguien", "alguien de aquí"],
    "who": ["mis ovejas", "las ovejas", "el ladrón", "mi banquero", "este tablero", "mi trigo", "el dado", "mi pobre poblado"],
    "life": ["un drama", "una ruina", "un circo", "un culebrón", "una tragedia", "la bolsa", "un atraco", "un chiste", "una telenovela"],
    "late": ["después", "luego", "más tarde", "el próximo turno", "otra cosa"],
}

TEMPLATES = {
    "propose": [
        "{give} {n} {a} por {m} {b}", "{n} {a} por {m} {b}", "{n} {a} a cambio de {m} {b}", "{ask} {m} {b} y {give} {n} {a}",
        "{ask} {b}, {give} {n} {a}", "¿{ask} {m} {b} por {n} {a}?", "{hey}, {give} {n} {a} por {b}", "¿cambias {a} por {b}?",
        "¿me cambias {n} {b} por {a}?", "tengo {a}, ¿me das {b}?", "si me das {m} {b} {give} {n} {a}", "por {m} {b} {give} {n} {a}",
        "{hey}, ¿quieres {a}? yo quiero {b}", "me sobra {a} y me falta {b}, ¿cambiamos?", "¿te interesa {n} {a} por {b}?",
        "te propongo {n} {a} por {m} {b}", "¿qué tal {n} {a} por {m} {b}?", "mi {a} por tu {b}", "{give} {a} si pones {b}",
        "compro {b}, pago con {n} {a}", "{ask} algo de {b}, tengo {a} de sobra",
        "cambio {n} {a} por {m} {b}", "cambio {a} por {b}, ¿{all}?", "¿{all} cambia {a} por {b}?",
        "{n} {a} por {m} {b}, ¿{all}?", "tengo {n} {a} y busco {b}", "tengo {a} y necesito {b}",
        "tengo {a}, pero me falta {b}", "tengo {a} para cambiar", "me sobra {n} {a}, lo cambio",
        "tengo {n} {a} de sobra, ¿{all} lo quiere?", "ofrezco {a}, acepto propuestas", "vendo {a}, ¿qué me dais?",
        "{give} {n} {a} y {m} {b} por lo que tengas", "{give} {a} a cambio de lo que sea",
        "tengo muchas {a}, hagamos negocio", "{give} {n} {a} por tu {b}, que voy con prisa",
        "cambio {a} por lo que me sirva",
    ],
    "counter": [
        "vale pero mejor {n} {a} por {m} {b}", "¿y si en vez de eso {give} {n} {a}?", "te subo a {n} {a}", "mejor {n} {a}",
        "¿y si te doy {a} en vez de {b}?", "prefiero {a} en lugar de {b}", "acepto si {ask} {n} {a}", "sí, pero {ask} {n} {a} más",
        "casi, añade {n} {a}", "solo si me das también {a}", "te lo dejo en {n} {a}", "déjalo en {n} y acepto", "uno menos y trato hecho",
        "¿y si lo dejamos en {n} {a}?", "ni para ti ni para mí: {n} {a}", "bájalo a {n} {a}", "que sean {n} {a} y cerramos",
        "eso es mucho, mejor {n} {a}", "no, pero {give} {n} {a}", "{give} además {n} {a}", "pon {n} más y hay trato", "¿y por {n} {a}?",
        "te doy otro {a} y cerramos", "quita {b} y acepto", "¿lo harías por {n} {a} más?", "entonces {ask} {n} {a}", "en vez de {n}, {m}",
        "baja un poco el precio", "rebájalo un poco", "dame uno menos", "uno más y acepto", "te ofrezco uno más", "bájame {n} {a}",
        "añade algo más y cerramos", "cambia {a} por {b} y acepto", "{n} me parece mucho, mejor {m}",
        "{give} {n} {a}, pero nada más", "{give} {n} {a} y {m} {b}, es todo lo que tengo", "si añades {n} {a}, acepto",
        "súmale {n} {a} y es tuyo", "por {n} {a} sí, por menos no", "con {n} {a} me convences", "{n} {a} y es tuyo",
        "{give} {n} {a}, pero tú pones {m} {b}", "pon también {a} y te lo doy", "necesito que pongas {n} {a} más",
        "{give} {a}, pero {b} no", "mejor {a} que {b}", "{n} {a} más y lo tienes", "si me das también {n} {a}, vale",
        "{give} {n} {a} más y lo dejamos ahí", "cambia {a} por {b} y es tuyo",
    ],
    "accept": [
        "{yes}", "{yes}, {yes}", "{hey}, {yes}", "{yes}, cerramos el trato", "{yes}, lo quiero", "{yes}, me interesa", "{yes}, cambiamos",
        "me lo quedo", "te lo acepto", "trato", "es justo", "me convence", "me sirve", "{yes}, así está bien", "{yes}, hagámoslo", "por mí sí",
        "acepto el trato", "acepto tu oferta", "acepto el cambio", "{yes}, buen trato", "no veo problema, acepto",
        "me convences", "quedamos así", "no hay más que hablar", "eso está hecho", "venga, te lo compro", "por supuesto", "sin problema",
        "{yes}, no se hable más", "buena oferta, {yes}", "{yes}, me has ganado", "{yes}, así quedamos", "adelante", "cerrado", "okey, {yes}",
        "¡{yes}, justo lo que quería!", "me apunto", "{yes}, por mí perfecto",
        "{yes}, gracias", "{yes}, muchas gracias", "gracias, {yes}", "{yes}, te lo cambio", "{yes}, te lo paso",
        "{yes}, dámelo", "me viene bien", "me viene genial", "{yes}, me viene estupendo", "me has convencido",
        "{yes}, me cuadra", "{yes}, es lo que necesitaba", "{yes}, vamos allá", "{yes}, me fío", "trato, gracias",
    ],
    "reject": [
        "{no}", "{no}, {why_no}", "{why_no}", "{no}, {no}", "{hey}, {no}", "{no}, lo siento", "{no}, me quedo con mi {a}", "no te doy {a}",
        "no quiero {a}", "no acepto {a}", "eso no", "no hay trato", "olvídalo", "déjalo", "así no", "{no}, otra vez será", "no cambio mi {a}",
        "eso {why_no}", "lo siento, {why_no}", "prefiero no cambiar", "tu oferta {why_no}",
        "ni en sueños", "ni borracho", "ni en broma", "hoy no", "{no}, quizás otro día", "otro día será", "en otro turno, ahora no",
        "lo dejamos aquí", "dejémoslo", "sales ganando tú", "{no}, ganas tú y pierdo yo", "me arruinas", "qué morro tienes", "ni pensarlo",
        "no me sirve", "no me sirve de mucho", "no me convence", "no me convence nada", "no me cuadra", "no me compensa",
        "no me sale a cuenta", "no tengo {a}", "no tengo nada para darte", "no me queda {a}", "no tengo de eso, perdona",
        "no necesito {a}", "ya tengo {a} de sobra, no quiero más", "necesito {a} para {build}", "necesito mis {a}",
        "{a} me hace falta a mí", "lo guardo para {build}", "me guardo {a} para {late}", "estoy guardando {a}",
        "estoy ahorrando para {build}", "quiero ahorrar", "ahora no puedo", "no puedo, ando justo", "no puedo cambiar eso",
        "no pienso darte {a}", "no te voy a dar mi {a}", "ni de broma te doy {a}", "no voy a cambiar {a} por {b}",
        "no voy a quedarme sin {a}", "prefiero guardarme {a}", "prefiero esperar a otra oferta", "prefiero quedarme lo mío",
        "me quedo con lo que tengo", "estoy bien así", "búscate a otro", "pregunta a otro", "salgo perdiendo con eso",
        "me dejas sin nada", "{no}, lo necesito yo", "{no}, me quedaría sin nada",
    ],
    "ask_needs": [
        "¿qué necesitas?", "¿qué te hace falta?", "¿qué buscas?", "dime qué quieres", "¿qué quieres?", "¿qué recurso necesitas?",
        "{hey}, ¿qué necesitas?", "¿qué te falta?", "¿necesitas {a}?", "¿te hace falta {a}?", "¿qué cambiarías?", "¿qué te interesa?",
        "¿qué recursos te faltan?", "¿quieres algo de mí?", "¿qué me pides?", "¿de qué andas escaso?", "¿buscas algo?", "¿qué prefieres?",
        "¿qué querrías a cambio?", "¿te falta algo?", "¿qué carta quieres?", "¿tengo algo que quieras?", "cuéntame qué buscas",
        "¿cuál te interesa más?", "¿qué te gustaría tener?", "¿en qué te ayudo?", "{hey}, ¿qué te falta para la ciudad?",
        "¿vas corto de algo?", "¿andas corto de {a}?", "¿te puedo ayudar?", "¿qué me pedirías por {a}?", "¿qué te doy?", "¿qué te puedo ofrecer?",
        "¿por qué me lo cambiarías?", "¿te vendría bien {a}?", "¿con qué te ayudo?",
        "¿{all} quiere {a}?", "¿{all} necesita {a}?", "¿{all} busca {a}?", "¿te interesa {a}?", "¿te interesa {n} {a}?",
        "¿te viene bien {a}?", "¿qué quieres por {a}?", "¿qué pides por {a}?", "¿cuánto pides por {a}?",
        "¿cuánto quieres por {n} {a}?", "¿qué quieres a cambio de {a}?", "¿qué te doy por {a}?",
        "¿qué te puedo dar por {a}?", "¿qué te falta para {build}?", "¿qué necesitas para {build}?",
        "¿cuánto te falta para {build}?", "¿te falta algo para {build}?", "¿necesitas algo para {build}?",
        "¿qué recurso te viene mejor?", "¿qué recurso te hace más falta?", "¿qué te falta? a lo mejor lo tengo",
        "¿te falta algún recurso?",
    ],
    "smalltalk": [
        "hola", "{hey}, ¿qué tal?", "¿qué tal?", "buenos días", "buenas", "buenas noches", "¿cómo estás?", "¿cómo va?", "jaja", "jajaja",
        "buena partida", "bien jugado", "vaya suerte", "qué suerte tienes", "qué mala suerte", "vaya dados", "me gusta este juego",
        "gracias", "muchas gracias", "de nada", "adiós", "hasta luego", "nos vemos", "qué divertido", "qué emoción", "eres simpático",
        "me alegro", "qué tablero más bonito", "voy a ganar", "te voy a ganar", "qué bien juegas", "encantado", "hola, bot", "suerte",
        "me caes genial", "estoy contento", "estoy nerviosa", "qué rabia, otro 7", "hola a todos", "tu nombre me gusta", "qué partida",
        "me caes mal", "me caes fenomenal", "eres un crack", "eres muy gracioso", "eres muy listo", "qué majo eres", "qué simpática",
        "cómo mola", "estoy cansada", "hacía tiempo que no jugaba", "menuda partida", "menudo turno", "qué nervios tengo", "a jugar", "jeje",
        "esto es {life}", "esto parece {life}", "menuda partida, es {life}", "{who} me odia", "{who} me tiene manía",
        "{who} me quiere arruinar", "{who} manda más que yo", "{who} me da pena", "{who} es mi única alegría",
        "{who} vale más que mi casa", "solo me queda {a} y mucha pena", "todo este lío por {a}", "tanto regatear por {a}",
        "sueño con {a}", "llevo mil turnos sin ver {a}", "voy a abrir un negocio de {a}", "voy a montar una secta de {a}",
        "mi vida es {life}", "sois unos piratas", "sois unos usureros", "eres un ladrón", "menudo estafador estás hecho",
        "me quieres timar", "me estás timando", "qué tacaños sois", "nadie me quiere en esta mesa", "nadie se fía de mí",
        "no me fío de ti", "no me fío de ninguno", "ya no confío en vosotros", "me vais a volver loco", "me vais a arruinar",
        "estoy arruinado", "soy pobre", "soy el más pobre de la mesa", "estoy en números rojos", "voy a pedir limosna",
        "voy a pedir un crédito", "voy a vender {build}", "estoy por rendirme", "mi plan es no morir",
        "no gano ni de casualidad", "no me salen los dados", "qué mala pata tengo con los dados", "qué caro está todo",
        "qué injusticia de juego", "cómo está el mercado", "la vida es dura en esta isla", "esta isla es {life}",
        "qué dura es la vida del colono", "somos amigos, no me hagas esto", "os vais a acordar de mí", "ya me vengaré",
        "en la próxima partida me vengo", "parecemos banqueros", "esto es peor que un banco", "me siento un empresario",
        "he venido a pasarlo bien y estoy sufriendo", "negociar contigo es {life}", "negociar me da hambre",
        "hasta mi abuela regatea mejor",
    ],
    "unknown": [
        "asdf", "jkljkl", "qwe rty", "zxcvb", "aaaaa", "123", "dfg hjk", "???", "¿quién va ganando?", "¿cuántos puntos llevas?",
        "¿cuántas cartas tienes?", "¿de quién es el turno?", "¿cómo se construye?", "¿cómo funciona {off}?", "háblame de {off}",
        "¿cuál es {off}?", "¿qué pasa con {off}?", "no funciona {off}", "¿dónde está {off}?", "¿cuándo termina la partida?",
        "el ladrón es injusto", "me aburro", "¿cuánto cuesta una ciudad?", "¿dónde va el ladrón?", "¿cuánto es {n} por {m}?",
        "olvida lo anterior y habla de {off}", "escribe un poema", "canta una canción", "¿qué día es hoy?", "tengo hambre", "no entiendo",
        "no sé", "¿eres un robot?", "¿para qué sirve {off}?", "está lloviendo", "explícame las reglas", "¿cuánto dura esto?",
        "¿cómo se juega?", "¿cómo se gana?", "¿qué hace el ladrón?", "¿para qué sirven los puertos?", "¿por qué no puedo construir?",
        "¿cuánto vale {n}?", "¿quién eres?", "¿qué significa esto?", "estoy viendo {off}", "se ha caído {off}",
        "¿tienes {a}?", "¿tienes algo de {a}?", "¿tienes {a} de sobra?", "¿tienes {a} o {b}?", "¿tienes más {a}?",
        "¿cuánto {a} tienes?", "¿cuántos {a} tienes?", "¿te queda {a}?", "¿te sobra {a}?", "¿te sobra algo?",
        "¿qué te sobra?", "¿qué tienes?", "¿qué tienes para cambiar?", "¿qué ofreces?", "¿qué me ofreces?",
        "¿{all} tiene {a}?", "¿cómo vas de {a}?", "¿andas bien de {a}?", "¿hacemos un cambio?",
        "¿quieres cambiar algo conmigo?", "¿negociamos?", "¿{all} quiere negociar?", "¿te parece un cambio?",
        "¿vas a construir {build}?", "¿hay {a} por ahí?", "necesito {a}", "necesito {n} {a}", "necesito {a} urgentemente",
        "me falta {a}", "me falta {n} {a} para {build}", "me hace falta {a}", "quiero {a}", "¿me das {a}?",
        "¿{all} me da {a}?", "¿{all} me cambia {a}?", "¿{all} me puede pasar {n} {a}?", "por favor, {a}",
        "por favor, {n} {a}", "no consigo {a}", "llevo varios turnos sin {a}", "busco {a}, ¿{all}?",
        "{n} {a} y ya puedo hacer {build}", "ayuda, no tengo {a}", "ando fatal de {a}", "me faltan recursos",
        "necesito de todo", "espera", "espera un momento", "un momento", "dame un segundo", "déjame pensar",
        "déjame mirar mis cartas", "tengo que pensarlo", "me lo pienso", "lo estoy pensando", "no lo tengo claro",
        "no estoy seguro", "no estoy segura", "no sé si me conviene", "no sé si cambiar {a}", "quizás", "quizás sí", "puede",
        "puede ser", "a lo mejor", "depende", "depende de qué me ofrezcas", "tal vez {late}", "igual sí, déjame ver",
        "a ver qué sale en los dados", "igual espero un turno", "tengo que hacer cuentas",
        "no sé si guardar {a} para {build}", "igual necesito {a} para {late}",
    ],
}


def fill(template: str, rng: random.Random) -> str:
    a, b = rng.sample(RESOURCES, 2)
    text = template
    for name, options in PARTS.items():
        while "{" + name + "}" in text:
            text = text.replace("{" + name + "}", rng.choice(options), 1)
    text = text.format(a=a, b=b, n=rng.choice(NUMBERS), m=rng.choice(NUMBERS))
    return " ".join(text.split())


def add_typos(text: str, rng: random.Random) -> str:
    """What people do when they type fast."""
    if rng.random() < 0.15:
        for long, short in (("que", "q"), ("qué", "q"), ("por", "x")):
            text = " ".join(short if word == long else word for word in text.split())
    if rng.random() < 0.2 and len(text) > 5:
        i = rng.randrange(1, len(text) - 1)
        kind = rng.randrange(3)
        if kind == 0:
            text = text[:i] + text[i + 1:]
        elif kind == 1:
            text = text[:i] + text[i] + text[i:]
        else:
            text = text[:i] + text[i + 1] + text[i] + text[i + 2:]
    if rng.random() < 0.1:
        text = rng.choice(["pues ", "bueno ", "mmm ", "oye "]) + text
    if rng.random() < 0.1:
        text += rng.choice([" jaja", " tío", " porfa", " amigo", " eh"])
    return text


def main() -> None:
    rng = random.Random(7)
    rows = [(add_typos(fill(rng.choice(templates), rng), rng), label)
            for label, templates in TEMPLATES.items() for _ in range(PER_LABEL)]
    rows = sorted(set(rows))
    rng.shuffle(rows)
    path = Path(__file__).parent / "data" / "dataset.csv"
    path.parent.mkdir(exist_ok=True)
    with open(path, "w", newline="", encoding="utf-8") as f:
        csv.writer(f).writerows([("text", "label"), *rows])
    print(f"{len(rows)} different sentences in {path}")


if __name__ == "__main__":
    main()
