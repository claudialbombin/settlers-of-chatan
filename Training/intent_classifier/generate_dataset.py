"""Writes data/dataset.csv: made-up player sentences with their intent."""
import csv
import random
from pathlib import Path

PER_LABEL = 1500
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
}

TEMPLATES = {
    "propose": [
        "{give} {n} {a} por {m} {b}", "{n} {a} por {m} {b}", "{n} {a} a cambio de {m} {b}", "{ask} {m} {b} y {give} {n} {a}",
        "{ask} {b}, {give} {n} {a}", "¿{ask} {m} {b} por {n} {a}?", "{hey}, {give} {n} {a} por {b}", "¿cambias {a} por {b}?",
        "¿me cambias {n} {b} por {a}?", "tengo {a}, ¿me das {b}?", "si me das {m} {b} {give} {n} {a}", "por {m} {b} {give} {n} {a}",
        "{hey}, ¿quieres {a}? yo quiero {b}", "me sobra {a} y me falta {b}, ¿cambiamos?", "¿te interesa {n} {a} por {b}?",
        "te propongo {n} {a} por {m} {b}", "¿qué tal {n} {a} por {m} {b}?", "mi {a} por tu {b}", "{give} {a} si pones {b}",
        "compro {b}, pago con {n} {a}", "{ask} algo de {b}, tengo {a} de sobra",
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
    ],
    "accept": [
        "{yes}", "{yes}, {yes}", "{hey}, {yes}", "{yes}, cerramos el trato", "{yes}, lo quiero", "{yes}, me interesa", "{yes}, cambiamos",
        "me lo quedo", "te lo acepto", "trato", "es justo", "me convence", "me sirve", "{yes}, así está bien", "{yes}, hagámoslo", "por mí sí",
        "acepto el trato", "acepto tu oferta", "acepto el cambio", "{yes}, buen trato", "no veo problema, acepto",
        "me convences", "quedamos así", "no hay más que hablar", "eso está hecho", "venga, te lo compro", "por supuesto", "sin problema",
        "{yes}, no se hable más", "buena oferta, {yes}", "{yes}, me has ganado", "{yes}, así quedamos", "adelante", "cerrado", "okey, {yes}",
        "¡{yes}, justo lo que quería!", "me apunto", "{yes}, por mí perfecto",
    ],
    "reject": [
        "{no}", "{no}, {why_no}", "{why_no}", "{no}, {no}", "{hey}, {no}", "{no}, lo siento", "{no}, me quedo con mi {a}", "no te doy {a}",
        "no quiero {a}", "no acepto {a}", "eso no", "no hay trato", "olvídalo", "déjalo", "así no", "{no}, otra vez será", "no cambio mi {a}",
        "eso {why_no}", "lo siento, {why_no}", "prefiero no cambiar", "tu oferta {why_no}",
        "ni en sueños", "ni borracho", "ni en broma", "hoy no", "{no}, quizás otro día", "otro día será", "en otro turno, ahora no",
        "lo dejamos aquí", "dejémoslo", "sales ganando tú", "{no}, ganas tú y pierdo yo", "me arruinas", "qué morro tienes", "ni pensarlo",
    ],
    "ask_needs": [
        "¿qué necesitas?", "¿qué te hace falta?", "¿qué buscas?", "dime qué quieres", "¿qué quieres?", "¿qué recurso necesitas?",
        "{hey}, ¿qué necesitas?", "¿qué te falta?", "¿necesitas {a}?", "¿te hace falta {a}?", "¿qué cambiarías?", "¿qué te interesa?",
        "¿qué recursos te faltan?", "¿quieres algo de mí?", "¿qué me pides?", "¿de qué andas escaso?", "¿buscas algo?", "¿qué prefieres?",
        "¿qué querrías a cambio?", "¿te falta algo?", "¿qué carta quieres?", "¿tengo algo que quieras?", "cuéntame qué buscas",
        "¿cuál te interesa más?", "¿qué te gustaría tener?", "¿en qué te ayudo?", "{hey}, ¿qué te falta para la ciudad?",
        "¿vas corto de algo?", "¿andas corto de {a}?", "¿te puedo ayudar?", "¿qué me pedirías por {a}?", "¿qué te doy?", "¿qué te puedo ofrecer?",
        "¿por qué me lo cambiarías?", "¿te vendría bien {a}?", "¿con qué te ayudo?",
    ],
    "smalltalk": [
        "hola", "{hey}, ¿qué tal?", "¿qué tal?", "buenos días", "buenas", "buenas noches", "¿cómo estás?", "¿cómo va?", "jaja", "jajaja",
        "buena partida", "bien jugado", "vaya suerte", "qué suerte tienes", "qué mala suerte", "vaya dados", "me gusta este juego",
        "gracias", "muchas gracias", "de nada", "adiós", "hasta luego", "nos vemos", "qué divertido", "qué emoción", "eres simpático",
        "me alegro", "qué tablero más bonito", "voy a ganar", "te voy a ganar", "qué bien juegas", "encantado", "hola, bot", "suerte",
        "me caes genial", "estoy contento", "estoy nerviosa", "qué rabia, otro 7", "hola a todos", "tu nombre me gusta", "qué partida",
        "me caes mal", "me caes fenomenal", "eres un crack", "eres muy gracioso", "eres muy listo", "qué majo eres", "qué simpática",
        "cómo mola", "estoy cansada", "hacía tiempo que no jugaba", "menuda partida", "menudo turno", "qué nervios tengo", "a jugar", "jeje",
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
