// The lamp light worked out by HouseLight.cs, looked up by position. Everything in the house and every raccoon uses it.
sampler2D _HouseLight; float4 _HouseRect; half _HouseLamps;   // rect: map corner, then one over the size

// n moves the lookup to the side a surface faces, so a wall is lit by its own room.
half4 HouseCell (float3 at, half3 n) { return tex2D(_HouseLight, (float2(at.x + n.x * 0.22, -at.z - n.z * 0.22) - _HouseRect.xy) * _HouseRect.zw); }
