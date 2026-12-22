// ControlNow 부팅 애니메이션 장면 (NowKit/Boot/gen_boot.py 가 만든 파일. 고치려면 거기서)
internal static class BootScene
{
    public static readonly int Light = 0xB47BFF, Dark = 0x7A2FE0, Ms = 980;
    public static readonly string[] Parts =
    {
        "S|M39,41h30c6,0 9.5,4 10.5,9.5l3,14c1,5.5 -5,8.5 -9.5,4l-6,-6h-26l-6,6c-4.5,4.5 -10.5,1.5 -9.5,-4l3,-14c1,-5.5 4.5,-9.5 10.5,-9.5z|p 54 57;s 60 320 0.4 1 b;a 60 200 0 1;r 340 470 0 -16 io;r 470 620 0 28 io;r 620 760 0 -12 io",
        "S|M42,51v9M37.5,55.5h9|p 54 57;s 60 320 0.4 1 b;a 60 200 0 1;r 340 470 0 -16 io;r 470 620 0 28 io;r 620 760 0 -12 io",
        "F|M62.8,55.5a4.2,4.2 0 1,0 8.4,0a4.2,4.2 0 1,0 -8.4,0z|p 54 57;s 60 320 0.4 1 b;a 60 200 0 1;r 340 470 0 -16 io;r 470 620 0 28 io;r 620 760 0 -12 io;s 770 830 1 0.93;s 830 910 1 1.0753",
        "W|800",
    };
}
