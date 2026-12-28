public enum BagFailReason
{
    None,
    // 쓰러진 대원의 장비
    Locked,
    LastAttack,
    // 칸이 가방 밖
    OutOfBag,
    // 다른 아이템과 겹침
    Overlap,
    // 정비 화면이 아님
    NotPrep,
    // 없는 Uid(에러 로그)
    NotFound,
    SaveFailed,
    FixedOrientation,
}
