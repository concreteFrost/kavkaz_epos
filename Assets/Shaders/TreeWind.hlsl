#ifndef KAVKAZ_TREE_WIND_INCLUDED
#define KAVKAZ_TREE_WIND_INCLUDED

// Плавная периодическая волна без выборок текстур и градиентного шума.
float TreeWindWave(float phase)
{
    float triangleWave = abs(frac(phase + 0.5) * 2.0 - 1.0);
    return triangleWave * triangleWave * (3.0 - 2.0 * triangleWave) * 2.0 - 1.0;
}

float3 TreeWindRotate(float3 value, float3 axis, float sine, float cosine)
{
    return value * cosine + cross(axis, value) * sine
        + axis * dot(axis, value) * (1.0 - cosine);
}

void TreeWind_float(
    float3 PositionOS, float3 NormalOS, float3 TangentOS, float Time,
    float2 WindDirection, float WindDensity, float WindStrength, float Ground,
    float BendHeight, float WindSpeed, float TrunkSway,
    float GustStrength, float GustSpeed,
    float LeafFlutter, float LeafSpeed, float LeafDensity,
    out float3 Position, out float3 Normal, out float3 Tangent)
{
    Position = PositionOS;
    Normal = NormalOS;
    Tangent = TangentOS;
    float windLength = length(WindDirection);
    if (WindStrength == 0.0 || windLength < 0.0001)
        return;

    float2 directionWS = WindDirection / windLength;
    float3 directionOS = TransformWorldToObjectDir(float3(directionWS.x, 0.0, directionWS.y), false);
    directionOS.y = 0.0;
    float directionLength = length(directionOS);
    if (directionLength < 0.0001)
        return;
    directionOS /= directionLength;

    float height = max(BendHeight, 0.0001);
    float h = saturate(PositionOS.y / height);
    float mask = Ground > 0.5 ? h * h * (3.0 - 2.0 * h) : 1.0;
    float maskDerivative = Ground > 0.5 ? 6.0 * h * (1.0 - h) / height : 0.0;

    // Фаза всего дерева зависит от его основания, а не от отдельных вершин.
    // При одинаковых настройках кора и листва получают один и тот же изгиб.
    float3 originWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
    float phase = dot(originWS.xz, directionWS) * WindDensity;
    float sway = TreeWindWave(Time * WindSpeed + phase);
    float gust = 1.0 + saturate(GustStrength) * TreeWindWave(Time * GustSpeed + phase);
    float bend = WindStrength * TrunkSway * sway * gust;

    // Мелкое движение добавляется только листве; основание остаётся закреплённым.
    if (LeafFlutter > 0.0)
    {
        float3 phaseGradient = (directionOS + float3(0.0, 1.0, 0.0)) * LeafDensity;
        float leafPhase = Time * LeafSpeed + phase + dot(PositionOS, phaseGradient);
        float ramp = frac(leafPhase + 0.5) * 2.0 - 1.0;
        float triangleWave = abs(ramp);
        float wave = triangleWave * triangleWave * (3.0 - 2.0 * triangleWave) * 2.0 - 1.0;
        float waveDerivative = 24.0 * triangleWave * (1.0 - triangleWave) * sign(ramp);
        float amplitude = WindStrength * LeafFlutter * gust;
        float3 gradient = amplitude * (mask * waveDerivative * phaseGradient
            + float3(0.0, maskDerivative * wave, 0.0));
        Position += directionOS * (amplitude * mask * wave);
        float determinant = max(1.0 + dot(gradient, directionOS), 0.0001);
        Normal -= gradient * (dot(directionOS, Normal) / determinant);
        Tangent += directionOS * dot(gradient, Tangent);
    }

    // Поворот сохраняет расстояние до основания и не растягивает дерево по высоте.
    float3 axis = cross(float3(0.0, 1.0, 0.0), directionOS);
    float sine, cosine;
    sincos(bend * mask, sine, cosine);
    float3 bendVelocity = cross(axis, Position);
    float angleDerivative = bend * maskDerivative;
    float determinant = max(1.0 + angleDerivative * bendVelocity.y, 0.0001);
    Normal.y -= angleDerivative * dot(bendVelocity, Normal) / determinant;
    Tangent += bendVelocity * (angleDerivative * Tangent.y);
    Position = TreeWindRotate(Position, axis, sine, cosine);
    Normal = normalize(TreeWindRotate(Normal, axis, sine, cosine));
    Tangent = normalize(TreeWindRotate(Tangent, axis, sine, cosine));
}

#endif
