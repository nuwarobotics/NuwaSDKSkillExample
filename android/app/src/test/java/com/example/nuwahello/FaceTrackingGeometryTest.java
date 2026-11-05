package com.example.nuwahello;

import org.junit.Test;
import static org.junit.Assert.*;

public class FaceTrackingGeometryTest {
    @Test public void parsesRecordedFrameAndMirrorsWithLetterboxing() {
        FaceTrackingGeometry face=FaceTrackingGeometry.parse("{\"height\":122,\"width\":122,\"x\":283,\"y\":206}");
        assertNotNull(face);
        // 1024x600: scale=1.25, horizontal offset=112, mirror swaps left/right.
        assertArrayEquals(new float[]{405.75f,257.5f,558.25f,410f},face.map(1024,600),0.001f);
    }
    @Test public void portraitKeepsAspectAndCentersVertically() {
        FaceTrackingGeometry face=FaceTrackingGeometry.parse("{\"x\":\"0\",\"y\":\"0\",\"width\":\"640\",\"height\":\"480\"}");
        assertNotNull(face);
        assertArrayEquals(new float[]{0,340,800,940},face.map(800,1280),0.001f);
    }
    @Test public void absentMalformedOrInvalidDataNeverLeavesAUsableFace() {
        for(String json:new String[]{null,"","null","[]","broken","{}",
            "{\"x\":0,\"y\":0,\"width\":0,\"height\":20}",
            "{\"x\":630,\"y\":0,\"width\":20,\"height\":20}",
            "{\"x\":\"NaN\",\"y\":0,\"width\":20,\"height\":20}"})
            assertNull("Should clear: "+json,FaceTrackingGeometry.parse(json));
    }
}
