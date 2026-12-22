using System;

namespace Lupinechecker.Detection
{
    public static class Pointer
    {
        public static bool Hits(float x, float y, float z, float dirX, float dirY, float dirZ, float radius, out float distance)
        {
            distance = x * dirX + y * dirY + z * dirZ;
            if (distance <= 0f)
                return false;

            float missX = x - dirX * distance, missY = y - dirY * distance, missZ = z - dirZ * distance;
            float reach = radius + distance * 0.02f;
            return missX * missX + missY * missY + missZ * missZ <= reach * reach;
        }
    }
}
