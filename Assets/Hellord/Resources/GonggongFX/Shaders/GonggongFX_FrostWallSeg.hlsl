// Gonggong Frost Wall v2 (fx_frostwall/v2, 5 Dec 2026): STANDING ice wall for the 3/4 camera.
// Same mechanics as v1 (one quad per crystal, each quad draws its slice of ONE bowed ridge, _AliveMask gaps with jagged broken ends,
// per-crystal y sorting, live tuning), but the ridge is a wall with real height: the ground footprint (thickness _DfPx in front + _DbPx
// behind) is extruded straight UP the screen by Hp(s) = _HfPx + crest(s); crest = hand-keyed jagged profile in FW_Crest (128x1).
//   horizontal wall: vertical front face ~22-28 px (hero 23 px) + lit top surface with a pale rim on the back (lit) edge.
//   vertical wall: side-on; lit-side long face + top band give thickness; the south end shows a blunt end cap.
// Per pixel, the 4 polyline segments prev2->prev, prev->this, this->next, next->next2 are evaluated (the screen-up extrusion slides
// along a vertical wall by up to 30 px, more than one ~19 px segment). Missing neighbours = wall-end extension (_CrRPx).
//   roof  = top surface (ground g = p - (0,h), h = Hp(s_g));  faces = vertical faces whose outward normal points screen-down.
//   outline = 1 px dark 0a0e1e around the drawn body (4 neighbours); cool contact shadow 3 px below the ground contact.
// Slice cut coordinate: lerp(surface ground s, chord s, _Vertness); _Vertness = |chord.y| / (|chord.x| + |chord.y|).
// No if-blocks on material floats (step / lerp selection only).
float fw_bit(float mask, float i) { return zmod(floor(mask / exp2(i) + 0.001), 2.0); }
float fw2_crest(float s)
{
    float x = zmod(s + _SOff, 128.0) + 0.5;          // texel i holds crest at s = i + 0.5
    float x0 = floor(x - 0.5);
    float f = x - 0.5 - x0;
    float a = ZTEX(_CrestTex, float2((zmod(x0, 128.0) + 0.5) / 128.0, 0.5)).r;
    float b = ZTEX(_CrestTex, float2((zmod(x0 + 1.0, 128.0) + 0.5) / 128.0, 0.5)).r;
    return lerp(a, b, f) * 8.0;
}
float fw2_tri(float x) { float t = zmod(x, 1.0); return 1.0 - 4.0 * abs(t - 0.5); }
// nodes around this crystal; e* = node is a wall end; x0/x3 = outer segments exist
void fw2_nodes(out float2 n0, out float2 n1, out float2 n2, out float2 n3, out float2 n4,
               out float e0, out float e1, out float e3, out float e4, out float x0, out float x3)
{
    float hasP = fw_bit(_Link, 0.0); float hasN = fw_bit(_Link, 1.0);
    float hasP2 = fw_bit(_Link, 2.0); float hasN2 = fw_bit(_Link, 3.0);
    float2 cP = _PrevPx.xy; float2 cN = _NextPx.xy; float2 cP2 = _Prev2Px.xy; float2 cN2 = _Next2Px.xy;
    n2 = float2(0.0, 0.0);
    float2 tEndP = cP - cP2; tEndP = tEndP / max(length(tEndP), 1e-3);
    float2 tEndN = cN - cN2; tEndN = tEndN / max(length(tEndN), 1e-3);
    float2 tP0 = -cN / max(length(cN), 1e-3);
    float2 tN0 = -cP / max(length(cP), 1e-3);
    n1 = lerp(tP0 * _CrRPx, cP, hasP);
    float2 extP = lerp(tP0 * _CrRPx, cP + tEndP * _CrRPx, hasP);
    n0 = lerp(extP, cP2, hasP2);
    n3 = lerp(tN0 * _CrRPx, cN, hasN);
    float2 extN = lerp(tN0 * _CrRPx, cN + tEndN * _CrRPx, hasN);
    n4 = lerp(extN, cN2, hasN2);
    e0 = 1.0 - hasP2; e4 = 1.0 - hasN2;
    e1 = 1.0 - hasP;  e3 = 1.0 - hasN;
    x0 = hasP; x3 = hasN;
}
// one polyline segment A->B (A at arc sA)
void fw2_seg(float2 p, float2 A, float2 B, float sA, float joinA, float joinB, float endA, float endB, float2 lit,
             out float solid, out float roof, out float rub, out float rs, out float fh, out float fHp, out float fs, out float fk)
{
    float2 ab = B - A; float Ls = max(length(ab), 1e-3); float2 tg = ab / Ls;
    float2 nrm = float2(-tg.y, tg.x); float2 nb = nrm * lerp(-1.0, 1.0, step(0.0, dot(nrm, lit)));
    float2 r = p - A;
    float ubp = dot(r, nb); float sgp = dot(r, tg);
    float slo = -joinA; float shi = Ls + joinB;
    float Df = _DfPx; float Db = _DbPx; float Hf = _HfPx;
    float h = Hf + 3.0;
    for (int it = 0; it < 5; it++)
    {
        float sg = sgp - h * tg.y;
        h = Hf + fw2_crest(sA + clamp(sg, slo, shi));
    }
    float sg = sgp - h * tg.y; float ubg = ubp - h * nb.y;
    roof = step(-Df, ubg) * step(ubg, Db) * step(slo, sg) * step(sg, shi);
    rub = ubg; rs = sA + sg;
    solid = roof;
    fh = -1.0; fHp = 1.0; fs = 0.0; fk = 0.0;
    float face = 0.0;
    {   // front long face (outward -nb), visible if nb.y > 0
        float vis = step(1e-3, nb.y);
        float hf = (ubp + Df) / max(nb.y, 1e-3);
        float sgf = sgp - hf * tg.y;
        float Hpf = Hf + fw2_crest(sA + clamp(sgf, slo, shi));
        float ok = vis * step(-1e-4, hf) * step(hf, Hpf + 1e-4) * step(slo, sgf) * step(sgf, shi);
        solid = max(solid, ok);
        float upd = ok * (1.0 - face);
        fh = lerp(fh, hf, upd); fHp = lerp(fHp, Hpf, upd); fs = lerp(fs, sA + sgf, upd); fk = lerp(fk, 1.0, upd);
        face = max(face, ok);
    }
    {   // lit-side (back) long face, visible if nb.y < 0
        float vis = step(nb.y, -1e-3);
        float hb = (ubp - Db) / min(nb.y, -1e-3);
        float sgb = sgp - hb * tg.y;
        float Hpb = Hf + fw2_crest(sA + clamp(sgb, slo, shi));
        float ok = vis * step(-1e-4, hb) * step(hb, Hpb + 1e-4) * step(slo, sgb) * step(sgb, shi);
        solid = max(solid, ok);
        float upd = ok * (1.0 - face);
        fh = lerp(fh, hb, upd); fHp = lerp(fHp, Hpb, upd); fs = lerp(fs, sA + sgb, upd); fk = lerp(fk, 3.0, upd);
        face = max(face, ok);
    }
    {   // end caps at the wall ends, visible if the outward end tangent points screen-down
        float tgys = lerp(tg.y, -1e-3, step(abs(tg.y), 1e-3));
        float visA = endA * step(-tg.y, -1e-3) * step(1e-3, abs(tg.y));
        float heA = sgp / tgys;
        float ubeA = ubp - heA * nb.y;
        float HpeA = Hf + fw2_crest(sA);
        float okA = visA * step(-1e-4, heA) * step(heA, HpeA + 1e-4) * step(-Df, ubeA) * step(ubeA, Db);
        float tgys2 = lerp(tg.y, 1e-3, step(abs(tg.y), 1e-3));
        float visB = endB * step(1e-3, tg.y);
        float heB = (sgp - Ls) / tgys2;
        float ubeB = ubp - heB * nb.y;
        float HpeB = Hf + fw2_crest(sA + Ls);
        float okB = visB * step(-1e-4, heB) * step(heB, HpeB + 1e-4) * step(-Df, ubeB) * step(ubeB, Db);
        solid = max(solid, max(okA, okB));
        float updA = okA * (1.0 - face);
        fh = lerp(fh, heA, updA); fHp = lerp(fHp, HpeA, updA); fs = lerp(fs, sA, updA); fk = lerp(fk, 2.0, updA);
        face = max(face, okA);
        float updB = okB * (1.0 - face);
        fh = lerp(fh, heB, updB); fHp = lerp(fHp, HpeB, updB); fs = lerp(fs, sA + Ls, updB); fk = lerp(fk, 2.0, updB);
    }
}
void fw2_proj(float2 p, float2 A, float2 B, float sA, out float d, out float s)
{
    float2 ab = B - A; float ll = max(dot(ab, ab), 1e-4);
    float t = zsat(dot(p - A, ab) / ll);
    d = length(p - (A + ab * t));
    s = sA + t * sqrt(ll);
}
// Evaluate the wall at pp: solid + surface attributes + slice-cut coordinate
void fw2_eval(float2 pp, float2 n0, float2 n1, float2 n2, float2 n3, float2 n4, float s0, float s1, float s2, float s3,
              float e0, float e1, float e3, float e4, float x0, float x3,
              out float solid, out float roof, out float rub, out float rs, out float fh, out float fHp, out float fs, out float fk, out float coord)
{
    float2 lit = lerp(float2(0.0, 1.0), float2(-1.0, 0.0), step(0.5, _Vertness));
    float J = _JoinPx;
    solid = 0.0; roof = 0.0; rub = 0.0; rs = 0.0; fh = -1.0; fHp = 1.0; fs = 0.0; fk = 0.0;
    for (int k = 0; k < 4; k++)
    {
        float fkk = float(k);
        float is0 = step(fkk, 0.5); float is2 = step(1.5, fkk) * step(fkk, 2.5); float is3 = step(2.5, fkk);
        // default k == 1: n1 -> n2
        float2 A = n1; float2 B = n2; float sA = s1;
        float jA = 1.0 - e1; float jB = 1.0; float enA = e1; float enB = 0.0; float ex = 1.0;
        // k == 0: n0 -> n1
        A = lerp(A, n0, is0); B = lerp(B, n1, is0); sA = lerp(sA, s0, is0);
        jA = lerp(jA, 1.0 - e0, is0); jB = lerp(jB, 1.0 - e1, is0); enA = lerp(enA, e0, is0); enB = lerp(enB, e1, is0); ex = lerp(ex, x0, is0);
        // k == 2: n2 -> n3
        A = lerp(A, n2, is2); B = lerp(B, n3, is2); sA = lerp(sA, s2, is2);
        jA = lerp(jA, 1.0, is2); jB = lerp(jB, 1.0 - e3, is2); enA = lerp(enA, 0.0, is2); enB = lerp(enB, e3, is2);
        // k == 3: n3 -> n4
        A = lerp(A, n3, is3); B = lerp(B, n4, is3); sA = lerp(sA, s3, is3);
        jA = lerp(jA, 1.0 - e3, is3); jB = lerp(jB, 1.0 - e4, is3); enA = lerp(enA, e3, is3); enB = lerp(enB, e4, is3); ex = lerp(ex, x3, is3);
        float so, ro, ru, rss, f_h, f_Hp, f_s, f_k;
        fw2_seg(pp, A, B, sA, J * jA, J * jB, enA, enB, lit, so, ro, ru, rss, f_h, f_Hp, f_s, f_k);
        so *= ex; ro *= ex;
        float newRoof = ro * (1.0 - roof);
        rub = lerp(rub, ru, newRoof); rs = lerp(rs, rss, newRoof);
        roof = max(roof, ro);
        float hasFace = step(0.5, f_k) * ex;
        float newFace = hasFace * (1.0 - step(0.0, fh)) * (1.0 - ro);
        fh = lerp(fh, f_h, newFace); fHp = lerp(fHp, f_Hp, newFace); fs = lerp(fs, f_s, newFace); fk = lerp(fk, f_k, newFace);
        solid = max(solid, so);
    }
    // chord s: projection of the pixel on the wall chord (straight line first crystal -> last crystal), scaled to arc length.
    // _ChordDir.xy = unit chord * (_TotalPx / chord length); _ChordS = chord s of this crystal. Continuous everywhere.
    float cs = _ChordS + dot(pp, _ChordDir.xy);
    float sSurf = lerp(fs, rs, roof);
    coord = lerp(sSurf, cs, _Vertness);
}
// body mask of this quad at pp (geometry solid, alive, inside this slice, grown, not crumbled)
float fw2_body(float solid, float coord, float lb, float rb, float lo, float hi, float aliveMe, float grown)
{
    float inSlice = step(lb - 0.001, coord) * step(coord, rb + 0.001) * step(lo, coord) * step(coord, hi);
    return solid * aliveMe * inSlice * grown;
}
float4 FW_Frag(float2 p, float2 w)
{
    float i = _Seg;
    float n = max(_SegN, 2.0);
    float hasP = fw_bit(_Link, 0.0); float hasN = fw_bit(_Link, 1.0);
    float2 n0, n1, n2, n3, n4; float e0, e1, e3, e4, x0, x3;
    fw2_nodes(n0, n1, n2, n3, n4, e0, e1, e3, e4, x0, x3);
    float s2 = _ArcPx;
    float s1 = s2 - length(n1 - n2);
    float s0 = s1 - length(n0 - n1);
    float s3 = s2 + length(n3 - n2);
    float s4 = s3 + length(n4 - n3);
    float hasP2 = fw_bit(_Link, 2.0); float hasN2 = fw_bit(_Link, 3.0);
    // node coordinates in the blended cut coordinate (arc s vs chord s)
    float b0 = lerp(s0, _ChordS + dot(n0, _ChordDir.xy), _Vertness);
    float b1 = lerp(s1, _ChordS + dot(n1, _ChordDir.xy), _Vertness);
    float b2 = lerp(s2, _ChordS + dot(n2, _ChordDir.xy), _Vertness);
    float b3 = lerp(s3, _ChordS + dot(n3, _ChordDir.xy), _Vertness);
    float b4 = lerp(s4, _ChordS + dot(n4, _ChordDir.xy), _Vertness);
    // slice bounds: halfway to the neighbouring crystals; wall-end nodes at the ends
    float lb = lerp(b0, 0.5 * (b1 + b2), hasP);
    float rb = lerp(b4, 0.5 * (b2 + b3), hasN);
    // outer bounds of the neighbouring slices (for the outline / contact shadow: no seam at alive slice joins)
    float L0 = lerp(b0, 0.5 * (b0 + b1), hasP2);
    float R4 = lerp(b4, 0.5 * (b3 + b4), hasN2);
    float aliveMe = fw_bit(_AliveMask, i);
    float aliveL = fw_bit(_AliveMask, max(i - 1.0, 0.0)) * hasP;
    float aliveR = fw_bit(_AliveMask, min(i + 1.0, n - 1.0)) * hasN;
    float brkL = hasP * (1.0 - aliveL);
    float brkR = hasN * (1.0 - aliveR);
    float g = zsat(_Form);
    float mid = _TotalPx * 0.5;
    float front = g * (mid + 6.0);
    // samples: 0 centre, 1..4 neighbours (outline), 5..7 above by 1..3 px (contact shadow)
    float bodyC = 0.0; float bodyN = 0.0; float bodyUp = 0.0; float wallC = 0.0; float solidC = 0.0;
    float roofC = 0.0; float rubC = 0.0; float rsC = 0.0; float fhC = -1.0; float fHpC = 1.0; float fsC = 0.0; float fkC = 0.0; float coC = 0.0;
    float loC = 0.0; float hiC = 0.0;
    for (int q = 0; q < 8; q++)
    {
        float fq = float(q);
        float2 off = float2(0.0, 0.0);
        off = lerp(off, float2( 1.0, 0.0), step(0.5, fq) * step(fq, 1.5));
        off = lerp(off, float2(-1.0, 0.0), step(1.5, fq) * step(fq, 2.5));
        off = lerp(off, float2(0.0,  1.0), step(2.5, fq) * step(fq, 3.5));
        off = lerp(off, float2(0.0, -1.0), step(3.5, fq) * step(fq, 4.5));
        off = lerp(off, float2(0.0,  1.0), step(4.5, fq) * step(fq, 5.5));
        off = lerp(off, float2(0.0,  2.0), step(5.5, fq) * step(fq, 6.5));
        off = lerp(off, float2(0.0,  3.0), step(6.5, fq));
        float solid, roof, rub, rs, fh, fHp, fs, fk, coord;
        fw2_eval(p + off, n0, n1, n2, n3, n4, s0, s1, s2, s3, e0, e1, e3, e4, x0, x3,
                 solid, roof, rub, rs, fh, fHp, fs, fk, coord);
        float jx = dot(p + off, float2(0.37, 0.61));
        float jl = fw2_tri((jx + 3.0 * i) / 4.0) * 1.2 + fw2_tri(jx * 0.7 / 7.0) * 0.8;
        float lo = lb + brkL * jl;
        float hi = rb - brkR * jl;
        float grown = step(abs(coord - mid), front);
        float dOn = step(0.0, _Debris);
        float body = fw2_body(solid, coord, lb, rb, lo, hi, aliveMe, grown) * (1.0 - dOn);
        // whole alive wall at this sample (this slice + neighbouring alive slices): outline only at the wall's outer edge / broken ends
        float inL = aliveL * step(L0 - 0.001, coord) * step(coord, lb + 0.001);
        float inR = aliveR * step(rb - 0.001, coord) * step(coord, R4 + 0.001);
        float wall = solid * grown * max(step(0.5, body), max(inL, inR)) * (1.0 - dOn);
        float isC = step(fq, 0.5);
        bodyC = lerp(bodyC, body, isC);
        roofC = lerp(roofC, roof, isC); rubC = lerp(rubC, rub, isC); rsC = lerp(rsC, rs, isC);
        fhC = lerp(fhC, fh, isC); fHpC = lerp(fHpC, fHp, isC); fsC = lerp(fsC, fs, isC); fkC = lerp(fkC, fk, isC); coC = lerp(coC, coord, isC);
        loC = lerp(loC, lo, isC); hiC = lerp(hiC, hi, isC);
        wallC = lerp(wallC, wall, isC);
        solidC = lerp(solidC, solid * grown * (1.0 - dOn), isC);
        bodyN = max(bodyN, wall * step(0.5, fq) * step(fq, 4.5));
        bodyUp = max(bodyUp, wall * step(4.5, fq));
    }
    // broken-end markers
    float beL = brkL * step(loC, coC) * step(coC, loC + 1.0);
    float beR = brkR * step(coC, hiC) * step(hiC - 1.0, coC);
    float frL = brkL * step(loC + 1.0, coC) * step(coC, loC + 3.0);
    float frR = brkR * step(coC, hiC - 1.0) * step(hiC - 3.0, coC);
    // ---- shading, Endesga ice ramp row 0 (0 181425, 1 124e89, 2 0099db, 3 2ce8f5, 4 c0cbdc, 5 ffffff)
    float Df = _DfPx; float Db = _DbPx;
    float v = zsat((rubC + Df) / (Df + Db));            // roof across: 0 front lip .. 1 back (lit) rim
    float ri = 2.0;
    ri = lerp(ri, 1.0, step(v, 0.30));
    ri = lerp(ri, 3.0, step(0.80, v));
    ri = lerp(ri, 4.0, step(0.93, v));
    float gk = floor(rsC / 13.0);
    float goff = zhash1(gk) * 0.6 + 0.2;
    float gcr = step(abs(zmod(rsC / 13.0, 1.0) - goff) * 13.0, 0.5);
    ri = lerp(ri, 1.0, gcr * step(0.25, v) * step(v, 0.85) * step(0.35, zhash1(gk + 17.0)));
    float fhn = zsat(fhC / max(fHpC, 1.0));             // face: 0 floor .. 1 top
    float fi = 1.0;
    fi = lerp(fi, 2.0, step(0.80, fhn));
    fi = lerp(fi, 3.0, step(0.93, fhn));
    fi = lerp(fi, 0.0, step(fhn, 0.18));
    float ck = floor(fsC / 12.0);
    float coff = zhash1(ck) * 0.6 + 0.2;
    float ccr = step(abs(zmod(fsC / 12.0, 1.0) - coff) * 12.0, 0.5);
    float segOn = step(0.62, zhash1(floor(fhn * 4.0) + zhash1(ck + 17.0) * 9.0));   // short, broken crack segments
    float crack = ccr * segOn * step(0.06, fhn) * step(fhn, 0.9);
    fi = lerp(fi, 0.0, crack);
    float li = 2.0;                                     // lit-side face (vertical wall)
    li = lerp(li, 1.0, step(fhn, 0.2));
    li = lerp(li, 3.0, step(0.85, fhn));
    li = lerp(li, 1.0, crack);
    fi = lerp(fi, li, step(2.5, fkC) * step(fkC, 3.5));
    float ei = 1.0;                                     // end caps
    ei = lerp(ei, 2.0, step(0.6, fhn));
    ei = lerp(ei, 0.0, step(fhn, 0.14));
    fi = lerp(fi, ei, step(1.5, fkC) * step(fkC, 2.5));
    float idx = lerp(fi, ri, roofC);
    idx = lerp(idx, 0.0, zsat(frL + frR) * bodyC);       // fracture face: darkest blue
    float3 col = zramp(_RampTex, 0.0, idx);
    float bedge = zsat(beL + beR) * bodyC;
    float3 OUTC = float3(0.0392157, 0.0549020, 0.1176471);   // 0a0e1e, the frozen low-wall outline
    col = lerp(col, OUTC, bedge);
    // ---- outline 1 px + contact shadow
    // outline / shadow only outside the WHOLE alive wall, so an overlapping neighbour quad never paints over another slice
    // a quad only draws outline / shadow near its own slice (+ neighbouring slices): a far overlapping quad must not paint
    // its outline over another slice's body
    float nearOwn = step(L0 - 2.0, coC) * step(coC, R4 + 2.0);
    // centre inside the solid ridge (any slice, incl. dead ones) -> never an outline pixel: kills slice-join seams from overlapping quads
    float outline = (1.0 - solidC) * bodyN * nearOwn;
    float shadow = (1.0 - wallC) * (1.0 - outline) * bodyUp * nearOwn;
    float3 SHC = float3(0.0392157, 0.0705882, 0.1490196);   // 0a1226 cool contact tint
    float3 outc = col;
    outc = lerp(outc, OUTC, outline);
    outc = lerp(outc, SHC, shadow * _ShadowK);
    float cov = max(bodyC, max(outline, shadow * step(0.001, _ShadowK)));
    // shadow is a translucent darkening: approximate by mixing with nothing -> use alpha? cutout shader: output opaque colour.
    // Use a dithered shadow instead so the floor shows through (coverage 0/1 pattern) - handled below.
    float dith = step(zhash(floor(w) * 0.73), _ShadowK);
    float shadowD = shadow * dith;
    outc = lerp(col, OUTC, outline);
    outc = lerp(outc, SHC, shadowD);
    cov = max(bodyC, max(outline, shadowD));
    // ---- glow twin: pale rim glints on the lit rim of the roof, slow breath, capped
    float rim = roofC * step(0.93, v);
    float br = 0.8 + 0.2 * floor((0.5 + 0.5 * cos(_FxTime * 6.2831853 / 2.4)) * 4.0 + 0.5) / 4.0;
    float3 gl = zramp(_RampTex, 0.0, 3.0) * rim * br * _GlowGain;
    gl = min(gl, float3(_GlowCap, _GlowCap, _GlowCap));
    float isG = step(0.5, _Layer);
    float covG = bodyC * step(0.5, rim);
    return float4(lerp(outc, gl, isG), lerp(cov, covG, isG));
}
