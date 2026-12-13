# Juego Incremental

Proyecto Unity de un juego **incremental / idle**: acumulas recursos, compras generadores y mejoras, y el progreso sigue creciendo.

## Requisitos

- [Unity Hub](https://unity.com/download)
- Unity **6000.0 LTS** (o la versión indicada en `ProjectSettings/ProjectVersion.txt`)
- Módulo **Windows Build Support** si vas a exportar a PC

## Abrir el proyecto

1. Instala Unity Hub y la Editor Version del `ProjectVersion.txt`.
2. En Hub → **Open** → selecciona esta carpeta (`juego-incremental`).
3. Abre la escena `Assets/Scenes/Main.unity` (cuando exista) o crea una escena nueva y añade un GameObject con `GameManager`.

## Estructura

```
Assets/
  Scripts/
    Core/          # Bucle de juego, recursos, guardado
    Generators/    # Producción pasiva / compras
    UI/            # Enlaces a la interfaz
  Scenes/
  ScriptableObjects/
```

## Primer commit de diseño

Loop mínimo previsto:

1. Clic / acción manual → gana recurso base.
2. Comprar generadores que producen por segundo.
3. Mejoras que multiplican producción.
4. Guardado local automático.

## Repo

Remoto: `https://github.com/Rassus/juego-incremental`
