// Instancing.hlsl
#ifndef GRASS_INSTANCED_INCLUDED
#define GRASS_INSTANCED_INCLUDED

// Declaración de la estructura y buffer para los datos por instancia
// Esto debe coincidir exactamente con la estructura en C#
struct InstanceData {
    float4x4 m;         // Matriz TRS de la instancia: posición, rotación y escala
    // float4 color;     // opcional: si quieres color por instancia
};

// Buffer estructurado que contiene todas las matrices de las instancias
StructuredBuffer<InstanceData> _PerInstanceData;

// Función que se usa en Shader Graph para instancing
// Position: posición del vértice local de la brizna
// InstanceID: id de la instancia (del 0 al N-1)
// OutPosition: salida de la posición transformada
// OutNormal: salida de la normal transformada
void Instancing_float(float3 Position, float InstanceID, out float3 OutPosition, out float3 OutNormal)
{
    uint id = (uint)InstanceID;                // Convertimos el ID de float a uint
    InstanceData data = _PerInstanceData[id];  // Accedemos a la matriz de la instancia correspondiente

    // Transformamos la posición del vértice con la matriz de la instancia
    OutPosition = mul(data.m, float4(Position, 1)).xyz;

    // Transformamos el vector "up" (0,1,0) para calcular la normal
    OutNormal = mul((float3x3)data.m, float3(0, 1, 0));
}

#endif
