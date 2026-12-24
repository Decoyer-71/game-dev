#ifndef JIANGHU_FOOTING
#define JIANGHU_FOOTING

// 싸우는 땅의 높이. WorldStage.Footing 이 넣는다.
float _JianghuFooting;

// 카메라를 보고 선 이펙트의 아랫자락은 땅 밑으로 들어가 일자로 잘린다.
// 화면의 자리는 그대로 두고 깊이만 땅 바로 위로 당겨, 자락까지 온전히 그린다.
float4 AboveGround(float3 world)
{
    float4 clip = TransformWorldToHClip(world);
    float3 eye = GetCameraPositionWS();
    float ground = _JianghuFooting + 0.04;
    if (world.y < ground && eye.y > ground + 0.1)
    {
        float4 near = TransformWorldToHClip(lerp(world, eye, (ground - world.y) / (eye.y - world.y)));
        clip.z = near.z / near.w * clip.w;
    }
    return clip;
}
#endif
