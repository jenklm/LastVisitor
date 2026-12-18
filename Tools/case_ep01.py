"""EP.01 「마지막 체크인」 case data → Assets/_Project/Resources/Data/case_ep01.json (with validation)."""
import json, os, re, sys

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Resources", "Data", "case_ep01.json")


def L(s, t):
    return {"s": s, "t": t}


# ============================================================ items
items = [
    # ---- physical evidence
    dict(id="H00", type="evidence", title="피해자의 상태", person="victim", time="21:12",
         summary="강도윤은 책상 옆에 쓰러져 있다. 뒤통수에 둔기로 맞은 상처. 몸이 아직 따뜻하다.",
         detail="사망한 지 얼마 되지 않았다. 둔탁한 소리가 들린 21:12 무렵과 맞아떨어진다.\n상처는 둥글고 묵직한 물체에 의한 것으로 보인다. 칼이나 독의 흔적은 없다."),
    dict(id="H01", type="evidence", title="전자 키 로그 출력물", person="manager",
         summary="프런트 단말기에서 출력한 2층 객실 출입 기록. 한 줄이 지워져 있다.",
         detail="[호텔 루멘 전자 키 로그 — 2층]\n\n20:31   201   객실 키 (신규 발급)\n20:50   203   객실 키 (투숙객)\n21:05   ----   ------------------\n\n※ 21:17  관리자 계정(HAN_SJ)으로 1건 수정됨\n\n관리자 계정을 쓰는 사람은 지배인뿐이다."),
    dict(id="H02", type="evidence", title="피해자의 메모", person="victim",
         summary="203호 책상 위 수첩. 지배인의 이름과 98년 계약서가 적혀 있다.",
         detail="― 한 지배인. 98년 매매계약서.\n― 원본 / 사본 양도인 서명 불일치 → 위조?\n― 사본 보관자: H.S.J\n― 내일 오전 법무팀에 공개. 그 전에 본인 해명 들을 것.\n\n(마지막 줄에 밑줄이 두 번 그어져 있다.)"),
    dict(id="H03", type="evidence", title="비어 있는 장식장 자국", person="",
         summary="203호 선반의 먼지 위에 둥근 자국. 무언가 놓여 있던 자리만 깨끗하다.",
         detail="지름 13cm 정도의 둥근 받침이 놓였던 자국이다.\n다른 객실이라면 이 자리에 무엇이 있었을까?"),
    dict(id="H04", type="evidence", title="1998년 매매계약서 사본 2부", person="manager",
         summary="사무실 서랍 속 계약서 사본 두 장. 같은 문서인데 양도인 서명의 획이 다르다.",
         detail="호텔 루멘 부동산 매매계약서 (1998. 11. 3.)\n\n두 사본은 날짜·조항이 모두 같다. 그러나 양도인 서명의 마지막 획이 서로 다르다. 한 장은 덧그린 흔적이 있다.\n\n여백에 연필 메모: 「H.S.J 보관 — 외부 반출 금지」"),
    dict(id="H06", type="evidence", title="각인된 은색 라이터", person="guest", time="21:06",
         summary="프런트 금고 앞 바닥에 떨어져 있던 라이터. 'T.O.' 이니셜이 새겨져 있다.",
         detail="윤태오(Yoon Tae-O)의 이니셜과 같다.\n금고 다이얼 주변에는 새 긁힌 자국이 있다. 누군가 금고를 억지로 열려 한 것 같다."),
    dict(id="H07", type="evidence", title="박미정의 근무일지", person="cleaner",
         summary="린넨실 카트 위의 손글씨 일지. 오늘 밤 지배인의 움직임이 적혀 있다.",
         detail="[근무일지 — 박미정]\n\n19:30  2층 린넨 교체 완료\n20:42  마스터키 보관함 — 지배인님이 가져가심 (203 점검?)\n20:55  203호 강 선생님 수건 요청 (전화)\n21:10  라운지 정리\n21:15  비상계단에서 지배인님 마주침. 마스터키를 들고 내려가심. 얼굴이 하얬음.\n21:20  203 수건 전달 —\n\n(마지막 줄은 글씨가 심하게 흔들려 있다.)\n\n지배인은 이 일지의 존재를 몰랐을 것이다."),
    dict(id="H08", type="evidence", title="수건에 싸인 청동 장식품", person="manager",
         summary="프런트 뒤 분실물 서랍 안. 수건에 싸인 청동 등대 장식품, 받침에 검붉은 얼룩.",
         detail="받침의 지름이 203호 선반에 남은 자국과 같다.\n분실물 서랍은 프런트 안쪽에 있다. 손님이 드나들 수 있는 곳이 아니다."),
    dict(id="H09", type="evidence", title="복도의 단체 사진", person="stranger",
         summary="1998년 호텔 루멘 직원 단체 사진. 처음엔 네 명이었다. 지금은 다섯 명이다.",
         detail="사진 가장 오른쪽에 창백한 남자가 서 있다. 검은 코트. 복도에서 마주친 그 사람이다.\n1998년의 사진인데, 그는 지금과 똑같은 얼굴이다."),
    dict(id="H10", type="world", title="존재하지 않는 투숙객 명부", person="stranger",
         summary="새로 나타난 방의 낡은 명부. 체크인 기록이 없는 손님들의 이름이 적혀 있다.",
         detail="[미등록 투숙객 명부]\n\n1987. ―   이현\n1998. ―   이현\n2009. ―   이현\n…\n\n그리고 마지막 줄, 낯익은 필체로 내 이름이 적혀 있다.\n체크인: 오늘.   체크아웃: (공란)"),
    dict(id="N01", type="evidence", title="호텔 매각 기사", person="victim",
         summary="라운지의 신문. 호텔 루멘 매각과 인수사 측 강도윤 이사에 관한 기사.",
         detail="〈30여 년 역사 '호텔 루멘', 오늘 밤 마지막 영업〉\n\n…인수사 측 실사 책임자 강도윤 이사는 \"과거 거래의 권리관계까지 철저히 검증하겠다\"고 밝혔다. 1998년 소유권 이전 당시의 일부 서류에 대해서는 \"확인 중\"이라고만 답했다…"),
    # ---- testimony
    dict(id="T_M1", type="testimony", title="지배인: \"9시부터 로비에 있었다\"", person="manager", time="21:00",
         summary="한서진은 21시부터 사건이 날 때까지 프런트를 떠난 적이 없다고 말한다.",
         detail="\"저는 9시부터 줄곧 이 프런트에 있었습니다. 마감 정리를 하고 있었죠.\""),
    dict(id="T_Y1", type="testimony", title="윤태오: \"방에서 자고 있었다\"", person="guest", time="21:00",
         summary="윤태오는 21시 이후 202호에서 잠들어 있었다고 말한다.",
         detail="\"9시 넘어서는 내 방에서 잤어요. 술 한잔하고. 아무 소리도 못 들었어.\""),
    dict(id="T_Y2", type="testimony", title="윤태오: \"21:06, 로비엔 아무도 없었다\"", person="guest", time="21:06",
         summary="라이터를 보이자 윤태오가 털어놓았다. 금고를 열려고 프런트에 갔을 때 지배인은 없었다.",
         detail="\"강도윤이 금고에 맡긴 차용증, 그거 빼려고 갔어요. 9시 6분쯤. 근데 로비엔 아무도 없었어. 지배인도.\"\n\"맹세코 203호엔 안 갔어요!\""),
    dict(id="T_C1", type="testimony", title="박미정: 수건을 갖다주다 발견", person="cleaner", time="21:20",
         summary="박미정은 수건을 전달하러 갔다가 문이 열려 있어 들어갔고, 시신을 발견했다.",
         detail="\"수건을 갖다드리려고 갔는데 문이 살짝 열려 있었어요. 그래서 들어가 봤더니…\""),
    dict(id="T_C2", type="testimony", title="박미정: \"21:15 비상계단에서 지배인을 봤다\"", person="cleaner", time="21:15",
         summary="박미정은 21:15 비상계단에서 마스터키를 든 지배인과 마주쳤다고 털어놓았다.",
         detail="\"9시 15분쯤 비상계단에서 지배인님을 마주쳤어요. 손에 마스터키를 들고 계셨고요.\"\n\"퇴직금 정산을 지배인님이 하시니까… 무서워서 말을 못 했어요.\""),
    dict(id="T_S1", type="testimony", title="이현: \"여긴 기록된 것만 남아요\"", person="stranger",
         summary="정체불명의 남자, 이현의 말. 아무도 그를 기억하지 못한다.",
         detail="\"이 호텔은 오늘 밤 사라져요. 남는 건 기록뿐이죠. …당신도.\""),
    # ---- experience (what the player saw before the incident)
    dict(id="W1", type="experience", title="목격: 지배인이 203호로 들어갔다", person="manager", time="21:05",
         summary="21:05, 지배인이 비상계단 문으로 나와 203호에 노크하고 들어가는 것을 직접 봤다.",
         detail="분명히 봤다. 지배인은 손에 열쇠 꾸러미를 들고 있었다."),
    dict(id="W2", type="experience", title="목격: 203호 안의 두 목소리", person="victim", time="21:08",
         summary="21:08 무렵, 203호 문 너머에서 두 남자가 언성을 높이는 소리를 들었다.",
         detail="한 사람은 강도윤이었다. 다른 하나는 낮고 침착한 목소리였다."),
    dict(id="W3", type="experience", title="목격: 비어 있던 프런트", person="manager", time="21:06",
         summary="21:06 무렵, 로비 프런트에는 아무도 없었다. 지배인은 자리에 없었다.",
         detail="벨을 눌러도 아무도 나오지 않았다."),
    dict(id="W4", type="experience", title="기억: 201호의 청동 등대", person="", time="20:40",
         summary="내 객실(201호)에도 청동 등대 장식품이 있었다. 모든 객실에 하나씩 있다고 한다.",
         detail="생각보다 훨씬 무거웠다. 받침은 둥글고, 지름은 손바닥만 하다."),
    dict(id="W5", type="experience", title="목격: 윤태오와 강도윤의 언쟁", person="guest", time="20:35",
         summary="20:35, 2층 복도에서 윤태오와 강도윤이 돈 문제로 다투는 것을 봤다.",
         detail="강도윤: \"기한은 이번 주까지라고 했을 텐데요.\"\n윤태오: \"…두고 봐. 당신 뜻대로 다 될 것 같아?\""),
    dict(id="W6", type="experience", title="목격: 프런트 앞의 윤태오", person="guest", time="21:06",
         summary="21:06, 빈 프런트 앞에서 윤태오가 서성이고 있었다.",
         detail="\"지배인? 아까부터 안 보이던데.\" 그는 금고 쪽을 힐끔거렸다."),
    # ---- deductions
    dict(id="D1", type="deduction", title="추론: 지배인의 알리바이는 거짓이다", person="manager",
         summary="21시부터 로비에 있었다는 지배인의 말은, 그 시각 로비가 비어 있었다는 기록·목격과 정면으로 모순된다.",
         detail="한서진은 21:05~21:15 사이 프런트에 없었다. 그는 그 시간에 어디에 있었는가?"),
    dict(id="D2", type="deduction", title="추론: 출입 기록은 지배인 계정으로 지워졌다", person="manager",
         summary="21:05의 출입 기록은 21:17에 관리자 계정으로 삭제되었다. 누군가 203호 출입을 숨기려 했다.",
         detail="지워진 시각은 21:05 — 목격·일지가 가리키는, 지배인이 203호로 향한 시각과 같다."),
    dict(id="D3", type="deduction", title="추론: 지배인에게는 살해 동기가 있다", person="manager",
         summary="강도윤은 98년 계약서 위조를 내일 공개하려 했다. 위조된 사본의 보관자는 한서진이다.",
         detail="공개되면 한서진은 모든 것을 잃는다. 오늘 밤이 그것을 막을 마지막 기회였다."),
    dict(id="D4", type="deduction", title="추론: 흉기는 객실의 청동 장식품이다", person="",
         summary="203호 선반에서 사라진 것은 청동 등대 장식품이다. 둥글고 묵직한 받침은 상처와도 맞는다.",
         detail="그 장식품은 프런트 뒤, 손님이 들어갈 수 없는 곳에서 발견되었다."),
    dict(id="D5", type="deduction", title="추론: 윤태오는 거짓말을 했다 — 하지만", person="guest",
         summary="윤태오는 방에서 잤다고 했지만 21:06 프런트에 있었다. 다만 그 시각 203호에는 지배인이 있었다.",
         detail="그가 숨긴 것은 금고 절도 미수다. 살인과는 시간이 맞지 않는다."),
]

# ============================================================ npcs
npcs = [
    dict(id="manager", name="한서진", role="호텔 지배인", age="38세", presentDefault="그건 잘 모르겠군요.",
         profile="호텔 루멘에서 스무 해 넘게 일한 지배인. 침착하고 예의 바르다. 객실 열쇠와 출입 기록을 관리한다.\n사건 이후에도 이상할 만큼 차분하다."),
    dict(id="guest", name="윤태오", role="장기 투숙객 (202호)", age="35세", presentDefault="그게 뭐요. 나랑 상관없어.",
         profile="호텔에 오래 머물고 있는 손님. 감정적이다. 피해자와 돈 문제로 공개적으로 다퉜다."),
    dict(id="cleaner", name="박미정", role="청소 직원", age="51세", presentDefault="그건… 잘 모르겠어요.",
         profile="이십 년째 호텔 청소를 맡고 있다. 호텔 구조를 누구보다 잘 안다. 뭐든 수첩에 적어 두는 버릇이 있다.\n시신의 첫 발견자."),
    dict(id="stranger", name="이현", role="정체불명의 투숙객", age="29세(?)", presentDefault="그건 당신이 더 잘 알잖아요.",
         profile="체크인 기록이 없다. 다른 사람들은 그를 기억하지 못한다.\n검은 코트를 입고, 늘 복도 끝에 서 있다."),
    dict(id="victim", name="강도윤", role="피해자 · 인수사 실사 책임자 (203호)", age="42세", presentDefault="…",
         profile="호텔 루멘을 인수하는 개발회사의 이사. 소유권 이전 실사를 위해 묵고 있었다. 과거 계약 서류를 조사하던 중이었다."),
]

# ============================================================ topics
T = []


def topic(id, npc, label="", cond="", lines=(), effects=(), auto=False, once=True, present="", priority=0):
    T.append(dict(id=id, npc=npc, label=label, cond=cond, auto=auto, once=once, present=present, priority=priority,
                  lines=[L(*x) for x in lines], effects=list(effects)))


M, G, C, S = "manager", "guest", "cleaner", "stranger"
INV = "phase>=Investigation"

# ---------------- manager
topic("m_checkin", M, auto=True, cond="phase=Arrival", lines=[
    (M, "어서 오십시오, 호텔 루멘입니다. 비가 많이 오는군요."),
    ("narr", "초대장을 내밀자, 지배인은 한참 동안 그것을 들여다본다."),
    (M, "…초대장을 갖고 오셨군요. 예, 준비되어 있습니다. 201호입니다."),
    (M, "오늘이 저희 호텔의 마지막 영업일이라 손님이 많지 않습니다. 엘리베이터는 왼편에 있습니다."),
    (M, "필요한 게 있으면 언제든 프런트로 오십시오. 저는 늘 여기 있으니까요."),
], effects=["beat:B01"])
topic("m_greet_pre", M, auto=True, once=False, cond="phase=PreIncident", lines=[(M, "불편한 점은 없으십니까?")])
topic("m_hotel", M, "호텔에 대해", "phase=PreIncident", [
    (M, "1987년에 문을 열었습니다. 저는 막내 시절부터 이곳에서 일했지요."),
    (M, "내일이면 새 주인에게 넘어갑니다. 아마 허물겠지요. …아쉽지는 않습니다."),
])
topic("m_guests", M, "다른 손님들", "phase=PreIncident", [
    (M, "203호 강도윤 씨는 인수사 측 분입니다. 실사 때문에 오셨죠. 서류를 아주 꼼꼼히 보십니다."),
    (M, "202호 윤태오 씨는 장기 투숙객이시고, 청소는 박미정 여사님이 맡고 계십니다."),
])
topic("m_stranger", M, "검은 코트의 남자", "flag:met_stranger", [
    (M, "검은 코트요? 오늘 투숙객은 손님을 포함해 세 분뿐입니다."),
    (M, "…피곤하신 모양입니다. 비 오는 밤에는 복도 그림자가 길어지지요."),
], once=False)
topic("m_after", M, auto=True, cond=INV, lines=[
    (M, "…무슨 일이십니까. 경찰이 오기 전까지는 제가 이 호텔의 책임자입니다."),
])
topic("m_greet_inv", M, auto=True, once=False, cond=INV + "&topic:m_after".replace("topic:", "flag:topic:"), lines=[(M, "더 물으실 게 있습니까?")])
topic("m_alibi", M, "사건 당시 어디에 있었나요?", INV, [
    (M, "저는 9시부터 줄곧 이 프런트에 있었습니다. 마감 정리를 하고 있었죠."),
    (M, "자리를 비운 적은 없습니다. 손님들께서 언제 찾으실지 모르니까요."),
], effects=["give:T_M1"])
topic("m_victim", M, "피해자에 대해", INV, [
    (M, "강도윤 씨는 꼼꼼한 분이셨습니다. 과거 서류까지 하나하나 들여다보셨죠."),
    (M, "원한을 살 만한 분이었냐고요? …윤태오 씨와 다투시는 건 저도 봤습니다."),
])
topic("m_keys", M, "객실 출입 기록", INV, [
    (M, "전자 키 로그 말씀이시군요. 프런트 단말기에서 출력하실 수 있습니다."),
    (M, "보시면 아시겠지만, 그 시각 203호에 드나든 사람은 강도윤 씨 본인뿐입니다."),
])
topic("m_office", M, "사무실을 봐도 될까요?", INV, [
    (M, "…직원 사무실 말씀입니까. 잠그지는 않았습니다만, 보실 만한 건 없을 겁니다."),
])
topic("m_p_log", M, present="H01|D2", cond=INV, priority=1, lines=[
    (M, "…기록 수정 표시요? 마감 때 오류가 난 기록을 정리했을 뿐입니다."),
    (M, "관리자 계정은 저만 씁니다. 그게 무엇을 증명하죠?"),
], effects=["flag:m_pressed_log"])
topic("m_p_w1", M, present="W1", cond=INV, lines=[
    (M, "제가 203호에요? 잘못 보셨겠지요. 복도 조명이 어둡습니다."),
    ("narr", "그의 손가락이 카운터를 한 번 두드리다 멈췄다."),
])
topic("m_p_empty", M, present="W3|W6|T_Y2|D1", cond=INV, lines=[
    (M, "잠깐 화장실에 다녀왔을지도 모르지요. 그게 그렇게 중요합니까?"),
    ("player", "\"줄곧 프런트에 있었다\"고 하셨잖아요."),
    (M, "…말꼬리를 잡으시는군요."),
], effects=["flag:m_alibi_shaken"])
topic("m_p_cleaner", M, present="T_C2|H07", cond=INV, lines=[
    (M, "박 여사님이 그렇게 말했습니까? 나이가 드셔서 착각하신 겁니다."),
    (M, "그분 퇴직금 정산이 아직 남아 있다는 건… 아시는지 모르겠군요."),
])
topic("m_p_contract", M, present="H04|D3", cond=INV, lines=[
    (M, "…그 서류를 어디서 찾으셨습니까. 그건 호텔 내부 문서입니다."),
    (M, "98년 일은 저도 잘 모릅니다. 그때 저는 막내 직원이었으니까요."),
    ("narr", "연필 메모의 'H.S.J'를 가리키자, 그는 대답하지 않았다."),
])
topic("m_p_memo", M, present="H02", cond=INV, lines=[
    (M, "제 이름이요? 인수 과정에서 이것저것 물어보셨으니 메모하셨겠지요."),
])
topic("m_p_weapon", M, present="H08|D4", cond=INV, lines=[
    ("narr", "지배인의 눈이 아주 잠깐 흔들렸다."),
    (M, "분실물 서랍은… 누구나 열 수 있습니다. 프런트가 비어 있을 때라면."),
    ("player", "방금, 프런트를 비운 적이 없다고 하지 않았나요?"),
    (M, "……"),
])
topic("m_p_lighter", M, present="H06", cond=INV, lines=[
    (M, "윤태오 씨 라이터군요. 금고 앞에서요? 그분이 왜 거기에…"),
    (M, "그분께 직접 물어보시는 게 좋겠습니다."),
])

# ---------------- guest
topic("g_frontdesk", G, auto=True, cond="phase=PreIncident&flag:beat_B04", lines=[
    (G, "…뭐예요. 지배인 찾으러 왔어요? 아까부터 아무도 없어요."),
    (G, "벨을 몇 번이나 눌렀는데. 이 호텔은 마지막 날까지 이 모양이야."),
    ("narr", "그는 프런트 안쪽의 금고를 힐끔 보더니 시선을 돌렸다."),
], effects=["give:W6", "give:W3"])
topic("g_pre_money", G, "아까 다툰 일", "phase=PreIncident&has:W5", [
    (G, "엿들었으면 알겠네. 돈 문제예요. 남의 일에 신경 끄시죠."),
])
topic("g_after", G, auto=True, cond=INV, lines=[
    (G, "난 아무것도 안 했어요. 다툰 거? 그건… 그냥 말싸움이었다고."),
])
topic("g_alibi", G, "사건 당시 어디에?", INV, [
    (G, "9시 넘어서는 내 방에서 잤어요. 술 한잔하고. 아무 소리도 못 들었어."),
], effects=["give:T_Y1"])
topic("g_victim", G, "피해자와의 관계", INV, [
    (G, "…빌린 돈이 좀 있었어요. 갚으려고 했다고. 근데 그 인간이 기한을 안 줬어."),
    (G, "차용증까지 써 줬는데. 그걸 아예 금고에 맡겨 놓더라고."),
])
topic("g_stranger", G, "검은 코트의 남자", "flag:met_stranger", [
    (G, "그런 놈 없었어요. 이 호텔 손님은 나랑 강도윤, 그리고 당신뿐이었어."),
], once=False)
topic("g_p_lighter", G, present="H06|W6", cond=INV, priority=2, lines=[
    (G, "……그래. 프런트에 갔었어요."),
    (G, "강도윤이 금고에 맡긴 차용증, 그거 빼려고. 9시 6분쯤이었나."),
    (G, "근데 금고는 안 열리고, 로비엔 아무도 없었어. 지배인도. 벨을 눌러도 아무도 안 나오더라고."),
    (G, "맹세코 203호엔 안 갔어요! 금고 하나 못 여는 놈이 사람을 죽이겠어?"),
], effects=["give:T_Y2", "flag:yoon_confessed"])
topic("g_p_w5", G, present="W5", cond=INV, lines=[
    (G, "그래요, 싸웠어요. 하지만 그 사람 죽일 만큼 미친놈은 아니야."),
])
topic("g_p_alibi_y", G, present="T_M1", cond=INV + "&has:T_Y2", priority=1, lines=[
    (G, "로비에 계속 있었다고? 웃기네. 내가 갔을 땐 아무도 없었는데."),
])
topic("g_p_alibi_n", G, present="T_M1", cond=INV + "&!has:T_Y2", lines=[
    (G, "지배인이 그렇게 말했어요? …뭐, 그런가 보죠."),
    ("narr", "그는 뭔가 말하려다 입을 다물었다."),
])
topic("g_p_weapon", G, present="H03|H08|D4|W4", cond=INV, lines=[
    (G, "장식품? 객실마다 하나씩 있는 그 등대? 그게 왜요."),
])
topic("g_p_contract", G, present="H04|H02|D3", cond=INV, lines=[
    (G, "계약서? 그런 건 몰라요. …근데 강도윤이 지배인한테 뭔가 캐묻는 건 본 적 있어."),
    (G, "어제 로비에서. 지배인 얼굴이 하얗게 질리더라고."),
])

# ---------------- cleaner
topic("c_pre", C, auto=True, cond="phase<Incident", lines=[
    (C, "어머, 새 손님이시네. 하필 마지막 날 오셨어요. 비가 그치질 않네요…"),
])
topic("c_hotel", C, "이 호텔에서 오래 일하셨나요?", "phase<Incident", [
    (C, "벌써 이십 년이에요. 계단 하나, 문고리 하나까지 다 알아요."),
    (C, "지배인님이요? …꼼꼼하신 분이죠. 아주."),
])
topic("c_paper", C, "라운지의 신문", "phase<Incident", [
    (C, "오늘 아침 신문이에요. 우리 호텔 기사가 났더라고요. 203호 손님 얘기도요."),
])
topic("c_after", C, auto=True, cond=INV, lines=[
    (C, "제가… 수건을 갖다드리려고 갔는데, 문이 살짝 열려 있었어요. 그래서…"),
], effects=["give:T_C1"])
topic("c_towel", C, "수건은 언제 부탁받았나요?", INV, [
    (C, "아홉 시 조금 전에요. 프런트로 전화가… 아니, 제가 직접 받았던가. 정신이 없어서."),
    (C, "적어 놓은 게 있을 거예요. 전 뭐든 일지에 적거든요. 린넨실 카트 위에 있을 텐데…"),
], effects=["flag:hint_worklog"])
topic("c_manager", C, "그 시각 지배인은?", INV, [
    (C, "지배인님은… 로비에 계셨겠죠. 늘 그러시니까."),
    ("narr", "그녀는 눈을 마주치지 않았다."),
])
topic("c_stranger", C, "검은 코트의 남자", "flag:met_stranger", [
    (C, "검은 코트요? …아뇨, 못 봤어요."),
    (C, "그런데 이상하네요. 요즘 자꾸 누가 복도 끝에 서 있는 것 같아서."),
], once=False)
topic("c_p_log", C, present="H07", cond=INV + "&!has:T_C2", priority=2, lines=[
    (C, "…그걸 보셨군요."),
    (C, "네. 9시 15분쯤 비상계단에서 지배인님을 마주쳤어요. 손에 마스터키를 들고 계셨고요."),
    (C, "모른 척하라고는 안 하셨지만… 퇴직금 정산을 지배인님이 하시거든요. 무서웠어요."),
], effects=["give:T_C2"])
topic("c_p_keylog", C, present="H01|D2|D1", cond=INV + "&!has:T_C2", priority=1, lines=[
    (C, "기록이 지워져 있다고요? …그럼 저도 더는 숨길 수 없겠네요."),
    (C, "9시 15분쯤, 비상계단에서 지배인님을 봤어요. 마스터키를 들고 내려가시더라고요."),
], effects=["give:T_C2"])
topic("c_p_contract", C, present="H04|H02|D3", cond=INV, lines=[
    (C, "그 계약서… 예전에 지배인님이 밤늦게 옛 장부를 고치시는 걸 본 적이 있어요."),
    (C, "98년쯤 서류였던 것 같아요. 그땐 별생각 없었는데…"),
])
topic("c_p_weapon", C, present="H08|H03|D4", cond=INV, lines=[
    (C, "그건 객실마다 있는 등대 장식품이잖아요. 분실물 서랍에요?"),
    (C, "그 서랍은 프런트 사람만 열어요. 저도 열쇠가 없어요."),
])
topic("c_p_photo", C, present="H09|H10", cond=INV, lines=[
    (C, "98년 사진이네요. 저도 저기… 어머, 오른쪽 끝의 저 사람은 누구죠? 이런 사람이 있었나…"),
])

# ---------------- stranger
topic("s_hello", S, auto=True, lines=[
    (S, "당신도 초대장을 받았군요."),
    (S, "이 호텔은 오늘 밤 사라져요. 남는 건 기록뿐이죠. …당신도."),
], effects=["flag:met_stranger", "give:T_S1"])
topic("s_who", S, "당신은 누구죠?", "", [
    (S, "체크인 기록을 보면 알 수 있을 텐데요. …아, 없겠네요."),
])
topic("s_case", S, "사건에 대해 아는 게 있나요?", INV, [
    (S, "기록은 거짓말을 해요. 고칠 수 있으니까. 하지만 당신이 본 것은 아직 아무도 고치지 않았죠."),
    (S, "당신이 본 것을 믿어요. 그게 여기서 유일하게 수정되지 않은 기록이니까."),
])
topic("s_p_photo", S, present="H09|H10", lines=[
    (S, "그 사진 속의 나요? 나는 거기 있었어요. 늘 있었죠."),
    (S, "누군가 기록의 빈칸을 채워야 했으니까."),
])

# ============================================================ interactions
X = []


def inter(id, prompt, *cases):
    X.append(dict(id=id, prompt=prompt, cases=[dict(cond=c.get("cond", ""), text=c.get("text", ""), doc=c.get("doc", ""),
                                                      sound=c.get("sound", ""), effects=list(c.get("effects", []))) for c in cases]))


inter("i_entrance", "출입문", dict(text="밖은 폭우다. 길이 보이지 않는다. 오늘 밤은 이 호텔을 떠날 수 없다."))
inter("i_notice", "안내문 읽기", dict(text="「영업 종료 안내 — 호텔 루멘은 소유권 이전에 따라 오늘 밤을 마지막으로 영업을 종료합니다. 마지막 밤을 함께해 주신 모든 방문자께 감사드립니다. — 지배인 한서진」"))
inter("i_bell", "벨 누르기",
      dict(cond="phase=PreIncident&flag:beat_B04", sound="sfx_bell", text="딩— … 아무도 나오지 않는다. 프런트가 비어 있다.", effects=["give:W3"]),
      dict(cond="phase=Ending", sound="sfx_bell", text="딩— … 소리가 텅 빈 로비에 오래 울린다."),
      dict(sound="sfx_bell", text="딩—"))
inter("i_terminal", "프런트 단말기",
      dict(cond=INV + "&!has:H01", doc="H01", sound="sfx_page", effects=["give:H01"]),
      dict(cond=INV, doc="H01"),
      dict(text="프런트 단말기. 손님이 만질 물건은 아니다."))
inter("i_phone", "전화기",
      dict(cond=INV, sound="sfx_phone_ring", effects=["deduction"]),
      dict(cond="phase=Ending", text="수화기 너머로 빗소리만 들린다."),
      dict(text="구식 다이얼 전화기. 수화기를 들면 잡음이 들린다."))
inter("i_safe", "금고 살펴보기",
      dict(cond=INV + "&!has:H06", text="금고 앞 바닥에 무언가 떨어져 있다. 은색 라이터다.", effects=["give:H06"]),
      dict(cond=INV, text="굳게 잠긴 금고. 다이얼 주변에 새 긁힌 자국이 있다."),
      dict(text="손님들의 귀중품을 맡아 두는 프런트 금고."))
inter("i_lostfound", "분실물 서랍 열기",
      dict(cond=INV + "&has:H03&!has:H08", doc="H08", sound="sfx_stinger", effects=["give:H08"]),
      dict(cond=INV + "&has:H08", text="수건에 싸인 청동 장식품이 그대로 있다. 손대지 않는 편이 좋겠다."),
      dict(cond=INV, text="분실물 서랍. 우산, 장갑, 오래된 열쇠… 안쪽에 묵직한 수건 뭉치가 있다. 무엇인지는 아직 모르겠다."),
      dict(text="'분실물' 이라고 적힌 서랍. 프런트 안쪽이다."))
inter("i_keyrack", "열쇠 보관함",
      dict(cond=INV, text="객실 열쇠 보관함. 마스터키 고리에 열쇠가 걸려 있다. 열쇠 끝이 젖어 있다."),
      dict(text="객실 열쇠 보관함. 몇몇 고리가 비어 있다."))
inter("i_officedoor", "사무실 문", dict(text="직원 사무실. '관계자 외 출입 금지'. 잠겨 있다.", sound="sfx_door_locked"))
inter("i_office_desk", "책상 서랍 열기",
      dict(cond="!has:H04", doc="H04", effects=["give:H04"]),
      dict(doc="H04"))
inter("i_office_cabinet", "서류 캐비닛", dict(text="연도별 회계 서류가 빽빽하다. 1998년 칸만 텅 비어 있다."))
inter("i_newspaper", "신문 읽기",
      dict(cond="!has:N01", doc="N01", effects=["give:N01"]),
      dict(doc="N01"))
inter("i_elevator_1F", "엘리베이터 (2층으로)",
      dict(cond="flag:checked_in&phase<Ending", effects=["elevator:2F"]),
      dict(cond="phase=Ending", text="버튼을 눌러도 아무 반응이 없다."),
      dict(text="체크인부터 하자. 프런트는 정면에 있다."))
inter("i_elevator_2F", "엘리베이터 (1층으로)", dict(effects=["elevator:1F"]))
inter("i_window", "창밖 보기", dict(text="빗줄기가 유리창을 때린다. 길 건너편 가로등조차 보이지 않는다."))
inter("i_201_locked", "201호", dict(text="201호. 내 방이다. 체크인을 먼저 해야 한다."))
inter("i_202door", "202호",
      dict(cond="phase<Incident", text="202호. 잠겨 있다. 안에서 TV 소리가 희미하게 들린다.", sound="sfx_door_locked"),
      dict(text="202호. 윤태오의 방이다. 잠겨 있다.", sound="sfx_door_locked"))
inter("i_203door", "203호",
      dict(cond="phase=PreIncident&flag:beat_B04&!has:W2", sound="sfx_voices_muffled", text="문에 귀를 대 본다… 안에서 두 남자의 목소리가 들린다. 한 사람은 낮고 침착하다.", effects=["give:W2"]),
      dict(cond="phase=PreIncident&flag:beat_B04", text="안에서 여전히 낮은 말소리가 이어진다."),
      dict(text="203호. 잠겨 있다.", sound="sfx_door_locked"))
inter("i_204door", "204호", dict(text="204호. 빈 방이다. 오늘은 아무도 묵지 않는다.", sound="sfx_door_locked"))
inter("i_stairdoor", "비상계단", dict(text="직원용 비상계단. 바깥쪽에서는 열리지 않는다.", sound="sfx_door_locked"))
inter("i_linendoor", "린넨실", dict(text="린넨실. '직원 전용'. 잠겨 있다.", sound="sfx_door_locked"))
inter("i_photo", "사진 보기",
      dict(cond="flag:photo_changed&!has:H09", sound="sfx_stinger", doc="H09", effects=["give:H09"]),
      dict(cond="flag:photo_changed", doc="H09"),
      dict(text="1998년 호텔 루멘 직원 단체 사진. 네 사람. 젊은 시절의 지배인과 박미정이 보인다.", effects=["flag:saw_photo"]))
inter("i_bed201", "침대에서 쉬기",
      dict(cond="phase=PreIncident&flag:beat_B04", effects=["rest"]),
      dict(cond="phase=PreIncident", text="아직 잠이 오지 않는다. 호텔을 조금 더 둘러보자.", effects=["flag:visited_201"]),
      dict(text="지금은 잠을 잘 상황이 아니다."))
inter("i_guide201", "안내 책자",
      dict(text="〈호텔 루멘 객실 안내〉 모든 객실에는 호텔의 상징인 청동 '루멘 등대'가 놓여 있습니다. 1987년 개관 기념으로 제작된 이 장식품은 객실의 작은 등대가 되어 드릴 것입니다.", effects=["flag:visited_201"]))
inter("i_ornament201", "청동 장식품",
      dict(cond="!has:W4", text="청동 등대 장식품. 생각보다 훨씬 무겁다. 받침이 둥글다.", effects=["give:W4", "flag:visited_201"]),
      dict(text="201호의 청동 등대. 묵직하다."))
inter("i_wardrobe", "옷장", dict(text="빈 옷걸이 몇 개와 호텔 가운 한 벌.", effects=["flag:visited_201"]))
inter("i_body", "시신 살펴보기",
      dict(cond="!has:H00", text="강도윤. 책상 옆에 쓰러져 있다. 뒤통수에 둔기로 맞은 상처. 몸이 아직 따뜻하다.", effects=["give:H00"]),
      dict(text="더는 움직이지 않는다. 경찰이 오기 전까지 현장을 지켜야 한다."))
inter("i_memo", "수첩 읽기",
      dict(cond="!has:H02", doc="H02", effects=["give:H02"]),
      dict(doc="H02"))
inter("i_shelf203", "선반 살펴보기",
      dict(cond="!has:H03", text="선반의 먼지 위에 둥근 자국이 남아 있다. 무언가 놓여 있던 자리만 깨끗하다.", effects=["give:H03"]),
      dict(text="둥근 자국. 201호라면 이 자리에… 청동 등대가 있었다."))
inter("i_briefcase", "서류 가방",
      dict(text="열린 서류 가방. 인수 실사 서류 사이로 '98년 매매계약서 사본 대조 요청' 메모가 보인다.", effects=["flag:hint_contract"]))
inter("i_chair", "넘어진 의자", dict(text="의자가 넘어져 있다. 몸싸움이 있었던 것 같다. 하지만 오래 버티진 못한 듯하다."))
inter("i_worklog", "근무일지 읽기",
      dict(cond="!has:H07", doc="H07", effects=["give:H07"]),
      dict(doc="H07"))
inter("i_cart", "린넨 카트", dict(text="세탁물 자루와 접힌 수건들. 203호로 가져가려던 수건 한 묶음이 따로 놓여 있다."))
inter("i_archive", "낡은 명부 펼치기",
      dict(cond="!has:H10", doc="H10", sound="sfx_whisper", effects=["give:H10"]),
      dict(doc="H10"))
inter("i_archive_shelf", "기록 선반", dict(text="모든 칸에 같은 날짜가 적힌 장부가 꽂혀 있다. 오늘 날짜다."))
inter("i_receipt", "영수증 확인",
      dict(text="〈호텔 루멘 — 체크아웃 영수증〉\n201호  1박\n\n방문 기록이 수정되었습니다.", sound="sfx_page", effects=["end"]))
inter("i_lounge_book", "책장", dict(text="오래된 투숙객 방명록이 꽂혀 있다. 몇몇 페이지가 찢겨 나갔다."))

# ============================================================ deductions / hints / verdict
deductions = [
    dict(id="d1", a=["T_M1"], b=["W1", "W3", "W6", "T_Y2", "T_C2", "H07"], result="D1"),
    dict(id="d2", a=["H01"], b=["T_M1", "T_C2", "H07", "W1"], result="D2"),
    dict(id="d3", a=["H02", "N01"], b=["H04"], result="D3"),
    dict(id="d4", a=["H03", "H00"], b=["W4", "H08"], result="D4"),
    dict(id="d5", a=["H06", "W6", "T_Y2"], b=["T_Y1"], result="D5"),
]
hints = [
    dict(cond="phase=Arrival", text="프런트의 지배인에게 말을 걸어 체크인하자."),
    dict(cond="phase=PreIncident&!flag:beat_B02", text="로비 왼편의 엘리베이터를 타고 2층으로 올라가 보자."),
    dict(cond="phase=PreIncident&!flag:beat_B04", text="2층을 둘러보자. 201호에서 짐을 풀어도 좋다. 주변 소리에 귀를 기울여 보자."),
    dict(cond="phase=PreIncident", text="201호 침대에서 쉴 수 있다. 그 전에 프런트나 203호 앞을 살펴봐도 좋다."),
    dict(cond="phase=Incident", text="비명이 들린 203호로 가 보자."),
    dict(cond=INV + "&!has:H02", text="사건 현장인 203호를 꼼꼼히 조사하자. 책상, 선반, 시신."),
    dict(cond=INV + "&!has:T_M1", text="1층 프런트의 지배인에게 사건 당시 어디에 있었는지 물어보자."),
    dict(cond=INV + "&!has:H01", text="프런트 단말기에서 객실 출입 기록을 확인할 수 있다."),
    dict(cond=INV + "&!has:H07", text="박미정은 뭐든 일지에 적는다고 했다. 2층 린넨실을 찾아보자."),
    dict(cond=INV + "&!has:H04", text="피해자의 메모에 적힌 98년 계약서… 1층 직원 사무실(프런트 뒤)에 있을지도 모른다."),
    dict(cond=INV + "&has:H03&!has:H08", text="203호에서 사라진 장식품은 어디로 갔을까? 프런트 안쪽을 살펴보자."),
    dict(cond=INV + "&!has:H06", text="프런트 금고 주변을 살펴보자."),
    dict(cond=INV + "&has:H06&!has:T_Y2", text="라이터를 윤태오에게 '증거 제시'해 보자."),
    dict(cond=INV + "&!has:D1", text="수사 노트에서 지배인의 진술(T_M1)을 고르고 '연결하기'로 그와 모순되는 기록을 이어 보자."),
    dict(cond=INV + "&!has:D3", text="피해자의 메모와 계약서 사본을 연결해 보자."),
    dict(cond=INV, text="단서가 충분히 모였다. 로비의 전화기로 최종 추리를 제출하자."),
    dict(cond="phase=Ending", text="프런트로 가자."),
]
verdictChoices = [
    dict(id="culprit", title="강도윤을 죽인 사람은 누구인가?", options=[
        dict(id="manager", label="한서진 — 지배인"), dict(id="guest", label="윤태오 — 장기 투숙객"),
        dict(id="cleaner", label="박미정 — 청소 직원"), dict(id="stranger", label="이현 — 정체불명의 손님")]),
    dict(id="motive", title="범행 동기는 무엇인가?", options=[
        dict(id="forgery", label="98년 계약서 위조가 드러나는 것을 막기 위해"),
        dict(id="debt", label="빌린 돈과 차용증 문제를 없애기 위해"),
        dict(id="grudge", label="폐업과 해고에 대한 원한"),
        dict(id="none", label="동기 없는 우발적 다툼")]),
    dict(id="method", title="범행 수법은 무엇인가?", options=[
        dict(id="ornament", label="객실의 청동 등대 장식품으로 내리쳤다"),
        dict(id="poison", label="음료에 독을 탔다"),
        dict(id="choke", label="목을 졸랐다"),
        dict(id="push", label="밀쳐 넘어뜨렸다")]),
]
answer = dict(culprit="manager", motive="forgery", method="ornament",
              keyEvidence=["H01", "H07", "T_C2", "T_Y2", "W1", "W3", "H08", "D1", "D2", "D4"])
coreItems = ["W1", "W3", "W4", "H00", "H01", "H02", "H03", "H04", "H06", "H07", "H08", "T_M1", "T_Y2", "T_C2", "D1", "D3"]
truth = ("강도윤은 인수 실사 중 1998년 매매계약서의 서명이 위조되었다는 사실을 알아냈다. 위조된 사본을 보관해 온 사람은 지배인 한서진이었다.\n\n"
         "20:42 마스터키를 챙긴 한서진은 21:05 비상계단으로 올라와 203호에 들어갔다. 말다툼 끝에 21:12, 객실의 청동 등대 장식품으로 강도윤을 내리쳤다.\n\n"
         "21:15 비상계단으로 내려오다 박미정과 마주쳤고, 21:17 프런트에서 키 로그의 21:05 기록을 지운 뒤 흉기를 분실물 서랍에 숨겼다. 그리고 \"9시부터 로비에 있었다\"고 말했다.\n\n"
         "그러나 그 시각 로비는 비어 있었다. 윤태오가, 박미정의 일지가, 그리고 당신이 그것을 보았다.")
endings = [
    dict(id="correct", title="진실 복원", text=truth),
    dict(id="partial", title="불완전한 복원",
         text="범인은 맞혔다. 하지만 이야기의 일부가 어긋나 있다.\n\n" + truth + "\n\n<color=#D6AB5C>틀린 항목을 다시 확인하고 추리를 다시 제출할 수 있다.</color>"),
    dict(id="wrong", title="잘못된 기록",
         text="당신의 추리는 기록되었다. 그러나 호텔의 문은 닫히지 않았다.\n\n누군가는 여전히 거짓말을 하고 있다. 사건 당시 '로비'에 누가 있었는지, 다시 확인해 보자.\n\n<color=#D6AB5C>수사를 계속하거나 다시 추리할 수 있다.</color>"),
    dict(id="stranger", title="기록에 없는 사람",
         text="이현은 희미하게 웃었다.\n\"기록에 없는 사람은 누구도 해칠 수 없어요. …기록을 고칠 수 있는 사람이라면 몰라도.\"\n\n<color=#D6AB5C>이 사건의 범인은 기록 속에 있다. 다시 추리할 수 있다.</color>"),
    dict(id="collapse", title="기록 붕괴",
         text="세 번의 추리가 모두 기록과 어긋났다.\n경찰이 도착하기 전에 진실을 복원하지 못했다.\n호텔 루멘의 기록은 '그들'의 방식으로 확정되었다.\n\n— 203호의 손님은 혼자 넘어졌다. 21시 5분, 203호에 들어간 사람은 없다."),
]

# board images
IMG = {"H00": "thumb_H00", "H01": "thumb_H01", "H02": "thumb_H02", "H03": "thumb_H03", "H04": "thumb_H04", "H06": "thumb_H06",
       "H07": "thumb_H07", "H08": "thumb_H08", "H09": "thumb_H09", "H10": "thumb_H10", "N01": "thumb_N01", "W4": "thumb_W4"}
for it in items:
    if it["id"] in IMG:
        it["image"] = IMG[it["id"]]
    elif it["type"] == "testimony":
        it["image"] = "portrait_" + it["person"]

# timeline (lanes: victim / manager / guest / cleaner / player)
def TL(item, person, t, place, kind="fact", t2="", note=""):
    return dict(item=item, person=person, t=t, t2=t2, place=place, kind=kind, note=note)
timeline = [
    TL("", "player", "20:30", "로비 · 체크인"),
    TL("W5", "victim", "20:35", "2F 복도 · 윤태오와 언쟁", "witness"),
    TL("W5", "guest", "20:35", "2F 복도 · 강도윤과 언쟁", "witness"),
    TL("H07", "manager", "20:42", "마스터키 반출 (일지)"),
    TL("H01", "victim", "20:50", "203호 입실 (키 로그)"),
    TL("H07", "victim", "20:55", "수건 요청 (일지)"),
    TL("T_M1", "manager", "21:00", "로비 프런트", "claim", "21:20", "본인 진술"),
    TL("T_Y1", "guest", "21:00", "202호에서 잠", "claim", "21:20", "본인 진술"),
    TL("W1", "manager", "21:05", "2F 복도 → 203호", "witness"),
    TL("W3", "manager", "21:06", "프런트 비어 있음", "witness"),
    TL("W6", "guest", "21:06", "1F 프런트 앞", "witness"),
    TL("T_Y2", "guest", "21:06", "프런트 금고 시도", "fact"),
    TL("W2", "manager", "21:08", "203호 안 · 두 목소리", "witness"),
    TL("H07", "cleaner", "21:10", "라운지 정리 (일지)"),
    TL("H00", "victim", "21:12", "사망 추정 시각"),
    TL("phase", "player", "21:12", "201호에서 휴식 중", "fact", "21:20"),
    TL("T_C2", "manager", "21:15", "비상계단 · 마스터키", "fact"),
    TL("T_C2", "cleaner", "21:15", "비상계단 · 지배인과 마주침"),
    TL("H01", "manager", "21:17", "키 로그 수정 (관리자 계정)"),
    TL("T_C1", "cleaner", "21:20", "203호 · 시신 발견"),
]

data = dict(caseId="ep01", title="마지막 체크인", subtitle="호텔 루멘",
            introText="발신인 없는 초대장.\n날짜, 주소, 그리고 한 문장.\n\n<size=48>\"마지막 방문자가 되어 주세요.\"</size>",
            items=items, npcs=npcs, topics=T, interactions=X, deductions=deductions, hints=hints,
            verdictChoices=verdictChoices, answer=answer, coreItems=coreItems, endings=endings, truthText=truth, timeline=timeline)

# fill defaults
for it in items:
    for k in ("summary", "detail", "time", "person", "image"):
        it.setdefault(k, "")

# ============================================================ validation
ids = {i["id"] for i in items}
errs = []
atom_re = re.compile(r"^!?(flag:[\w:]+|has:\w+|phase(>=|<=|=|>|<)(Arrival|PreIncident|Incident|Investigation|Deduction|Ending)|count(>=|<=|=|>|<)\d+|items(>=|<=|=|>|<)\d+)$")


def check_cond(c, where):
    if not c:
        return
    for term in c.split("&"):
        for a in term.split("|"):
            a = a.strip()
            if not atom_re.match(a):
                errs.append(f"{where}: bad atom '{a}'")
            m = re.match(r"^!?has:(\w+)$", a)
            if m and m.group(1) not in ids:
                errs.append(f"{where}: unknown item {m.group(1)}")


def check_eff(e, where):
    for x in e:
        if x.startswith("give:") and x[5:] not in ids:
            errs.append(f"{where}: give unknown {x}")


for t in T:
    check_cond(t["cond"], t["id"]); check_eff(t["effects"], t["id"])
    for p in filter(None, t["present"].split("|")):
        if p not in ids:
            errs.append(f"{t['id']}: present unknown {p}")
    for l in t["lines"]:
        if l["s"] not in ("player", "narr") and l["s"] not in {n["id"] for n in npcs}:
            errs.append(f"{t['id']}: speaker {l['s']}")
for x in X:
    for c in x["cases"]:
        check_cond(c["cond"], x["id"]); check_eff(c["effects"], x["id"])
        if c["doc"] and c["doc"] not in ids:
            errs.append(f"{x['id']}: doc {c['doc']}")
for d in deductions:
    for i in d["a"] + d["b"] + [d["result"]]:
        if i not in ids:
            errs.append(f"deduction {d['id']}: {i}")
for h in hints:
    check_cond(h["cond"], "hint")
for i in answer["keyEvidence"] + coreItems:
    if i not in ids:
        errs.append("answer/core " + i)
if len({t["id"] for t in T}) != len(T):
    errs.append("duplicate topic id")
for e in timeline:
    if e["item"] not in ("", "phase") and e["item"] not in ids:
        errs.append("timeline item " + e["item"])
if errs:
    print("\n".join(errs)); sys.exit(1)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8") as f:
    json.dump(data, f, ensure_ascii=False, indent=1)
print(f"ok: {len(items)} items, {len(T)} topics, {len(X)} interactions -> {os.path.relpath(OUT)}")
print("interaction ids:", " ".join(x["id"] for x in X))
