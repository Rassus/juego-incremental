# Frontend (Unity UI / presentación)

Esta carpeta es del **front**. Escenas, UI Toolkit / uGUI, VFX, audio de interfaz, etc.

## Cómo conectarte al backend

1. En la escena hay (o debe haber) un GameObject con `GameBackendHost`.
2. Desde tus scripts:

```csharp
using Incremental.Backend.Api;
using Incremental.Backend.Host;

var api = GameBackendHost.Instance.Api;

api.StateChanged += RefreshUi;
api.ManualClick();
api.TryBuyGenerator(0);

// Lectura
api.ResourceAmount;
api.ProductionPerSecond;
api.Generators[i].DisplayName;
api.Generators[i].Owned;
api.Generators[i].NextCost;
```

No dependas de clases internas de `Backend/Core` ni `Backend/Generators` salvo ScriptableObjects de datos que el diseñador asigne en el Inspector del host.

## Responsabilidades

| Front | Back |
| --- | --- |
| Escenas, canvas, animaciones | Economía, generadores, save |
| Botones → `IGameApi` | `IdleGame` + balance |
| Formato visual de números (opcional) | Números crudos (`double`) |
