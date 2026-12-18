"""EP.02 「마지막 주문」 case data → Assets/_Project/Resources/Data/case_ep02.json (same schema/validation as EP.01)."""
import json, os, re, sys

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Resources", "Data", "case_ep02.json")


def L(s, t):
    return {"s": s, "t": t}


# ============================================================ items
items = [
    # ---- physical evidence
    dict(id="H00", type="evidence", title="피해자의 상태", person="victim", time="01:40",
         summary="노민기는 냉동창고 안쪽, 상자 사이에 웅크린 채 숨져 있다. 외상은 없다. 입가에 비닐 자국.",
         detail="몸은 차갑지만 아직 굳지 않았다. 손톱 밑에 얇은 비닐 조각.\n눈가가 풀려 있다 — 저항한 흔적이 거의 없다. 잠든 채 당했는가."),
    dict(id="H01", type="evidence", title="재발행 영수증 (#0417)", person="owner", time="01:52",
         summary="내 테이블(7번)에 놓인 영수증. 내가 시키지 않은 해장국이 찍혀 있다. '재발행' 표시.",
         detail="[루멘 다이너 — 영수증 #0417 (재발행)]\n\n테이블 7\n01:12   해장국 ······ 1\n00:45   커피 ········· 1\n\n※ 01:52 재발행 (관리자)\n\n나는 커피만 시켰다. 해장국은 누구의 주문인가?"),
    dict(id="H02", type="evidence", title="피해자의 수첩", person="victim",
         summary="피해자 트럭 조수석의 낡은 수첩. 매달 15일, 다이너, 그리고 '98 증인'이라는 글자.",
         detail="― 매달 15일. 다이너. 봉투.\n― 98년 증인 서명. 호텔 루멘 매매계약.\n― 호텔이 문 닫음. 다음 달부터는?\n― 서 사장 아들에게 말하자. 아버지 일을 알 테니.\n\n(마지막 장에 오늘 날짜와 '마지막 경고'라는 글자.)"),
    dict(id="H03", type="evidence", title="냉동창고 온도 기록지", person="owner",
         summary="냉동창고 문에 걸린 온도 기록지. 01:30~01:50 구간만 필체가 다르고 잉크가 새것이다.",
         detail="[냉동창고 온도 점검표]\n\n00:30  -18℃  (서)\n01:00  -18℃  (서)\n01:30  -18℃  (서) ← 획이 다르다\n01:50  -17℃  (서) ← 잉크가 번지지 않았다\n02:00  -12℃  (하)\n\n01:30과 01:50 사이에 문이 열려 있었다면 온도는 떨어지지 않고 올라갔어야 한다."),
    dict(id="H04", type="evidence", title="POS 변경 로그", person="owner",
         summary="카운터 POS의 관리자 메뉴. 01:52 주문 #0417의 테이블이 3번 → 7번으로 바뀌었다.",
         detail="[POS 변경 이력]\n\n01:12  #0417 신규  테이블 3  해장국 1\n01:52  #0417 수정  테이블 3 → 7  (관리자 PIN)\n01:52  #0417 영수증 재발행\n\n관리자 PIN을 아는 사람은 주인뿐이다. 3번 테이블은 노민기의 자리였다."),
    dict(id="H05", type="evidence", title="해장국 그릇의 가루", person="owner",
         summary="설거지통 맨 아래 그릇. 바닥에 녹다 만 흰 가루가 눌어붙어 있다.",
         detail="3번 테이블 그릇이다. 국물 자국 아래 흰 가루. 쓴 냄새.\n주방 선반의 수면 유도제 통은 뚜껑이 열려 있고, 절반이 비어 있다."),
    dict(id="H06", type="evidence", title="눈 위의 발자국", person="owner", time="01:25",
         summary="뒷문 밖 눈 위. 두 사람의 발자국이 냉동창고로 갔고, 한 사람의 발자국만 돌아왔다.",
         detail="큰 발자국 둘 — 하나는 끌리듯 흐트러져 있다. 돌아오는 발자국은 하나뿐이다.\n눈은 계속 내리고 있다. 곧 사라질 것이다."),
    dict(id="H07", type="evidence", title="하유진의 셀카 (01:17)", person="parttime", time="01:17",
         summary="뒷골목에서 찍은 셀카. 타임스탬프 01:17. 배경 유리창 너머로 주인이 그릇을 들고 홀로 나가는 모습.",
         detail="하유진의 휴대폰 사진. 담배를 문 셀카 뒤로 주방 유리창이 보인다.\n유리창 너머, 서지완이 쟁반을 들고 홀 쪽으로 가고 있다. 01:17.\n\n\"사장님이 직접 서빙하는 건 처음 봤어요.\""),
    dict(id="H08", type="evidence", title="1998년 계약서 증인란 사본", person="owner",
         summary="주인 사무실 금고 속 서류. 호텔 루멘 매매계약서의 증인란 — '노민기'의 서명.",
         detail="호텔 루멘 부동산 매매계약서 (1998. 11. 3.) 증인란 사본\n\n증인: 노 민 기 (서명)\n중개인: 서 ○ ○ (서명)   ← 주인의 아버지\n\n봉투 안에 현금 수령증 묶음. 매달 15일. 25년치."),
    dict(id="H09", type="evidence", title="개업 기념 사진 (1999)", person="stranger",
         summary="홀 벽의 개업 사진. 처음엔 세 명이었다. 지금은 네 명이다.",
         detail="사진 오른쪽 끝, 검은 코트의 남자. 1999년의 사진인데 지금과 같은 얼굴.\n호텔 루멘의 사진에서도 그를 봤다."),
    dict(id="H10", type="world", title="주문 안 된 주문표", person="stranger",
         summary="새로 생긴 주방 뒷문 안. 주문표 묶음. 전부 7번 테이블, 전부 내 이름.",
         detail="[주문표]\n7번  커피 1   — 1999. 3.\n7번  커피 1   — 2009. 11.\n7번  커피 1   — 오늘.\n\n그리고 맨 밑장: 7번  해장국 1  — (날짜 공란)"),
    dict(id="N01", type="evidence", title="지역 신문 — 호텔 루멘 폐업", person="victim",
         summary="카운터의 신문. 호텔 루멘 폐업과 '당시 거래 증인 수소문' 기사.",
         detail="〈호텔 루멘 폐업… 1998년 소유권 이전 서류 재조사〉\n\n…인수사 측은 당시 계약의 증인과 중개인을 찾고 있다고 밝혔다. 중개인은 2011년 사망했으며, 유족은 국도변에서 식당을 운영 중인 것으로 알려졌다…"),
    # ---- testimony
    dict(id="T_O1", type="testimony", title="서지완: \"노 기사는 1시 20분에 나갔다\"", person="owner", time="01:20",
         summary="주인은 노민기가 01:20쯤 계산을 하고 트럭으로 돌아갔다고 말한다.",
         detail="\"해장국 드시고 1시 20분쯤 나가셨어요. 눈이 와서 일찍 출발한다고.\""),
    dict(id="T_H1", type="testimony", title="하유진: \"물 갖다주고 주방에 있었다\"", person="parttime", time="01:00",
         summary="하유진은 01:00에 3번 테이블에 물을 갖다준 뒤 계속 주방에 있었다고 말한다.",
         detail="\"1시에 물 갖다드렸고요. 그 뒤로는 계속 주방에서 설거지했어요.\""),
    dict(id="T_H2", type="testimony", title="하유진: \"사실 담배 피우러 나갔었다\"", person="parttime", time="01:15",
         summary="사진을 보이자 하유진이 털어놓았다. 01:15~01:25 뒷골목에 있었고, 주인이 직접 서빙하는 걸 봤다.",
         detail="\"죄송해요, 01:15부터 10분 정도 뒷골목에서 담배 피웠어요. 사장님이 직접 해장국 들고 나가시는 거 봤고요. 처음 봤어요, 그런 거.\"\n\"그리고… 1시 25분쯤 사장님이 3번 테이블 아저씨를 부축해서 뒷문으로 나가셨어요.\""),
    dict(id="T_J1", type="testimony", title="정도훈: \"그 사람 몰라요\"", person="trucker", time="01:00",
         summary="정도훈은 피해자를 모른다고 말한다. 같은 배송 노선인데도.",
         detail="\"노민기? 몰라요. 얼굴만 몇 번 봤나. 트럭 기사들끼리 다 아는 건 아니라고.\""),
    dict(id="T_J2", type="testimony", title="정도훈: \"1시 33분, 뒷마당에서 소리가 났다\"", person="trucker", time="01:33",
         summary="수첩을 보이자 정도훈이 인정했다. 피해자에게 돈을 빌렸고, 01:33 화장실에서 뒷마당 쪽 둔탁한 소리를 들었다.",
         detail="\"…빌린 돈 있어요. 삼백. 그래서 모른 척한 거고.\"\n\"1시 33분쯤 화장실 창문 너머로 뒷마당에서 뭐가 쿵 하고 쓰러지는 소리가 났어요. 사장 목소리도 들렸고.\""),
    dict(id="T_S1", type="testimony", title="이현: \"주문은 기억보다 오래 남아요\"", person="stranger",
         summary="구석 자리의 남자. 아무도 그가 언제 들어왔는지 모른다.",
         detail="\"주문은 기억보다 오래 남아요. 당신 이름으로요.\"\n\"호텔에서도 그랬잖아요.\""),
    # ---- experience
    dict(id="W1", type="experience", title="목격: 주인과 노민기의 언쟁", person="owner", time="00:48",
         summary="00:48, 주방 뒤 통로에서 주인과 노민기가 낮은 목소리로 다투는 것을 봤다.",
         detail="노민기: \"15일이 지났어. 아버지 일, 알고 싶지 않아?\"\n서지완: \"여기서 그 얘기 하지 마요.\""),
    dict(id="W2", type="experience", title="목격: 주인이 직접 해장국을 날랐다", person="owner", time="01:18",
         summary="01:18, 아르바이트생이 아니라 주인이 직접 3번 테이블에 해장국을 가져다 주었다.",
         detail="주인은 그릇을 내려놓고도 한참 테이블 옆에 서 있었다."),
    dict(id="W3", type="experience", title="목격: 뒷문으로 부축되어 나간 노민기", person="owner", time="01:25",
         summary="01:25, 창가에서 보니 주인이 졸고 있는 노민기를 부축해 뒷문 밖 눈 속으로 데려갔다.",
         detail="\"트럭까지 모셔다 드릴게요.\" 하지만 트럭은 앞마당에 있다. 뒷마당에는 냉동창고뿐이다."),
    dict(id="W4", type="experience", title="기억: 나는 해장국을 시키지 않았다", person="", time="00:45",
         summary="내가 주문한 것은 커피 한 잔뿐이다. 영수증의 해장국은 내 주문이 아니다.",
         detail="00:45 커피. 그게 전부였다."),
    dict(id="W5", type="experience", title="목격: \"15일\"", person="victim", time="00:48",
         summary="노민기는 주인에게 '15일'을 말했다. 매달 15일에 무언가 받아 온 사람처럼.",
         detail="\"15일이 지났어.\" — 날짜가 아니라 약속처럼 들렸다."),
    dict(id="W6", type="experience", title="목격: 프린터가 혼자 울었다", person="owner", time="01:52",
         summary="01:52, 카운터의 영수증 프린터가 울렸다. 주인은 그때 POS 앞에 있었다.",
         detail="아무도 주문하지 않았는데 영수증이 출력됐다. 주인이 그것을 내 테이블로 가져왔다."),
    # ---- deductions
    dict(id="D1", type="deduction", title="추론: 주인의 '1시 20분 귀가'는 거짓이다", person="owner",
         summary="노민기는 01:25 뒷문으로 나갔고, 발자국은 하나만 돌아왔다. 01:33 뒷마당에서 소리가 났다.",
         detail="노민기는 트럭으로 돌아간 적이 없다. 서지완은 그 시간에 뒷마당에 있었다."),
    dict(id="D2", type="deduction", title="추론: 주문 기록은 관리자 권한으로 바뀌었다", person="owner",
         summary="#0417은 3번 테이블의 주문이었다. 01:52 관리자 PIN으로 7번(나)으로 바뀌고 영수증이 재발행됐다.",
         detail="피해자의 마지막 주문을 지우고 싶었다면, 가장 간단한 방법은 '다른 손님의 주문'으로 만드는 것이다."),
    dict(id="D3", type="deduction", title="추론: 주인에게 동기가 있다", person="owner",
         summary="노민기는 98년 위조의 증인이었고 25년간 돈을 받아 왔다. 호텔이 닫히자 주인의 아버지 일을 폭로하겠다고 압박했다.",
         detail="식당은 아버지가 남긴 전부이자 담보다. 폭로되면 모두 잃는다."),
    dict(id="D4", type="deduction", title="추론: 수면제는 주인이 나른 그릇에", person="owner",
         summary="주인이 직접 가져다 준 해장국 그릇에서 수면제 가루가 나왔다. 피해자는 잠든 채 끌려갔다.",
         detail="아르바이트생 대신 직접 서빙한 유일한 그릇이었다."),
    dict(id="D5", type="deduction", title="추론: 정도훈은 거짓말을 했다 — 하지만", person="trucker",
         summary="정도훈은 피해자에게 돈을 빌렸기에 모른 척했다. 그러나 범행 시각 그는 홀과 화장실에 있었다.",
         detail="그의 거짓말은 빚 때문이다. 살인과는 동선이 맞지 않는다."),
]

# ============================================================ npcs
npcs = [
    dict(id="owner", name="서지완", role="루멘 다이너 주인 · 주방장", age="44세", presentDefault="그건 저도 모르는 일입니다.",
         profile="아버지에게 물려받은 국도변 식당을 혼자 꾸려 간다. 말수가 적고, 손님에게는 지나치게 친절하다.\n사건 이후에도 주방을 떠나지 않는다."),
    dict(id="parttime", name="하유진", role="야간 아르바이트", age="22세", presentDefault="어… 그건 잘 모르겠는데요.",
         profile="석 달째 야간 근무. 피곤한 얼굴로 휴대폰을 들여다본다. 사진 찍는 게 취미다.\n냉동창고 문이 잠긴 것을 처음 발견했다."),
    dict(id="trucker", name="정도훈", role="장거리 트럭 기사", age="39세", presentDefault="나한테 왜 그래요.",
         profile="같은 노선의 배송 기사. 목소리가 크고 단정적이다. 피해자와 모르는 사이라고 한다."),
    dict(id="stranger", name="이현", role="구석 자리의 손님", age="29세(?)", presentDefault="그건 당신이 더 잘 알잖아요.",
         profile="주문 기록이 없다. 언제 들어왔는지 아무도 모른다.\n호텔 루멘에서 본 그 얼굴이다."),
    dict(id="victim", name="노민기", role="피해자 · 야간 배송 기사", age="58세", presentDefault="…",
         profile="국도를 25년 달린 기사. 매달 15일 이 식당에 들렀다. 1998년 호텔 루멘 매매계약서의 증인."),
]

# ============================================================ topics
T = []


def topic(id, npc, label="", cond="", lines=(), effects=(), auto=False, once=True, present="", priority=0):
    T.append(dict(id=id, npc=npc, label=label, cond=cond, auto=auto, once=once, present=present, priority=priority,
                  lines=[L(*x) for x in lines], effects=list(effects)))


O, H, J, S = "owner", "parttime", "trucker", "stranger"
INV = "phase>=Investigation"

# ---------------- owner
topic("o_welcome", O, auto=True, cond="phase=Arrival", lines=[
    (O, "어서 오세요. 눈이 많이 오죠. 아무 데나 앉으세요."),
    ("narr", "창가 7번 테이블. 유리창에 눈이 들러붙는다."),
    (O, "메뉴는 테이블에 있습니다. 주문은 저한테 하시면 돼요."),
], effects=["beat:B01"])
topic("o_order", O, "커피 한 잔 주세요", "phase=Arrival&flag:beat_B01&!flag:ordered", [
    (O, "커피 한 잔. 7번 테이블."),
    ("narr", "카운터의 POS가 짧게 울고, 영수증 한 장이 나온다. #0411."),
    (O, "눈 그칠 때까지 천천히 계세요."),
], effects=["order:coffee"])
topic("o_greet_pre", O, auto=True, once=False, cond="phase=PreIncident", lines=[(O, "더 필요한 거 있으세요?")])
topic("o_diner", O, "이 식당에 대해", "phase=PreIncident", [
    (O, "아버지가 99년에 열었어요. 국도 다니는 기사님들 밥집이죠."),
    (O, "호텔 루멘 아세요? 거기 손님들도 가끔 왔었는데… 이제 문 닫았다네요."),
])
topic("o_regular", O, "아까 그 손님은 누구죠?", "phase=PreIncident&has:W1", [
    (O, "노 기사님요. 단골이에요. …오늘은 좀 피곤하신 모양이더라고요."),
    (O, "별일 아닙니다. 외상값 얘기였어요."),
])
topic("o_stranger", O, "구석 자리의 남자", "flag:met_stranger", [
    (O, "구석요? 오늘 손님은 손님하고 노 기사님, 정 기사님 세 분인데요."),
    (O, "…밤에 눈 오면 창에 사람이 비쳐 보여요. 그런 거겠죠."),
], once=False)
topic("o_after", O, auto=True, cond=INV, lines=[
    (O, "…도로가 막혔어요. 경찰은 제설차 지나야 온답니다. 그때까진 제가 책임집니다."),
])
topic("o_greet_inv", O, auto=True, once=False, cond=INV + "&flag:topic:o_after", lines=[(O, "뭐 더 물어보실 거 있으세요.")])
topic("o_alibi", O, "노 기사는 언제 나갔죠?", INV, [
    (O, "해장국 드시고 1시 20분쯤 나가셨어요. 눈 와서 일찍 출발한다고요."),
    (O, "저는 그 뒤로 계속 주방하고 카운터에 있었고요."),
], effects=["give:T_O1"])
topic("o_victim", O, "피해자에 대해", INV, [
    (O, "25년 단골이에요. 매달 한 번은 오셨죠. 과묵한 분이고."),
    (O, "원한요? 기사님들끼리 돈 문제는 늘 있어요. 정 기사님하고도 뭐가 있었던 것 같고."),
])
topic("o_pos", O, "주문 기록", INV, [
    (O, "POS요? 주문은 다 거기 남습니다. 보셔도 돼요. 숨길 거 없어요."),
])
topic("o_freezer", O, "냉동창고", INV, [
    (O, "재고 창고예요. 하유진이 2시에 재고 확인하러 갔다가… 그렇게 됐죠."),
    (O, "온도 점검은 제가 30분마다 합니다. 기록지 보시면 돼요."),
])
topic("o_p_receipt", O, present="H01|W4|D2", cond=INV, priority=1, lines=[
    (O, "…아, 그거요. 테이블 번호를 잘못 눌러서 고친 겁니다. 흔한 실수예요."),
    ("player", "3번 테이블의 주문을, 제 테이블로요?"),
    (O, "……손님이 드신 걸로 착각했나 봅니다."),
], effects=["flag:o_pressed_receipt"])
topic("o_p_serve", O, present="W2|H07|T_H2", cond=INV, lines=[
    (O, "유진이가 자리를 비워서 제가 날랐어요. 그게 이상합니까?"),
    ("narr", "그는 행주를 쥔 손에 힘을 주었다."),
])
topic("o_p_backdoor", O, present="W3|H06|T_J2|D1", cond=INV, lines=[
    (O, "노 기사님이 졸아서… 바람 좀 쐬시라고 뒷문으로 모셨어요. 트럭까지 가신 줄 알았죠."),
    ("player", "트럭은 앞마당에 있습니다."),
    (O, "…눈 때문에 돌아가셨겠죠."),
], effects=["flag:o_alibi_shaken"])
topic("o_p_temp", O, present="H03", cond=INV, lines=[
    (O, "기록지요? 제가 쓴 겁니다. 손이 시려서 글씨가 달라졌겠죠."),
])
topic("o_p_bowl", O, present="H05|D4", cond=INV, lines=[
    ("narr", "주인의 시선이 주방 선반 쪽으로 아주 잠깐 움직였다."),
    (O, "…그 약은 제가 먹는 겁니다. 불면증이 있어서."),
])
topic("o_p_contract", O, present="H08|H02|D3", cond=INV, lines=[
    (O, "…그 서류를 어디서. 그건 아버지 유품입니다."),
    (O, "노 기사가 뭐라고 했든, 아버지는 이미 돌아가셨어요. 끝난 일이라고요."),
    ("player", "끝나지 않았으니까, 매달 15일에 봉투를 드린 거겠죠."),
    (O, "……"),
])

# ---------------- parttime
topic("h_pre", H, auto=True, cond="phase=PreIncident", lines=[
    (H, "아, 손님. 뭐 필요하세요? …저 지금 좀 바빠서요."),
    ("narr", "그녀는 휴대폰 화면에서 눈을 떼지 않았다."),
])
topic("h_pre_owner", H, "사장님은 어떤 분이에요?", "phase=PreIncident", [
    (H, "무뚝뚝한데 나쁜 분은 아니에요. 근데 오늘은 좀 이상해요. 손님 테이블을 자꾸 봐요."),
])
topic("h_after", H, auto=True, cond=INV, lines=[
    (H, "제가… 문을 열었는데… 아저씨가……"),
    (H, "죄송해요. 아직 손이 떨려서."),
])
topic("h_greet_inv", H, auto=True, once=False, cond=INV + "&flag:topic:h_after", lines=[(H, "…네, 말씀하세요.")])
topic("h_where", H, "사건 전에 어디 있었어요?", INV, [
    (H, "1시에 3번 테이블에 물 갖다드렸고요. 그 뒤로는 계속 주방에서 설거지했어요."),
], effects=["give:T_H1"])
topic("h_freezer", H, "냉동창고 문", INV, [
    (H, "2시 5분쯤 재고 확인하러 갔는데 문이 안에서 잠겨 있었어요. 그런 적 없거든요."),
    (H, "정전되고 나서 다시 가 보니까 열려 있었고… 그 안에……"),
])
topic("h_p_photo", H, present="H07|W2", cond=INV, priority=1, lines=[
    (H, "…그 사진 어떻게. 아, 네. 죄송해요. 1시 15분부터 10분쯤 뒷골목에서 담배 피웠어요."),
    (H, "사장님이 직접 해장국 들고 나가시는 거 봤어요. 처음 봤어요, 그런 거."),
    (H, "그리고 1시 25분쯤… 사장님이 3번 아저씨를 부축해서 뒷문으로 나가셨어요. 트럭 가는 줄 알았는데."),
], effects=["give:T_H2"])
topic("h_phone", H, "휴대폰 사진 좀 볼 수 있을까요?", INV + "&!has:H07", [
    (H, "사진요? 어… 그냥 셀카들인데. 아, 이거 1시 17분 거요."),
    ("narr", "담배를 문 셀카 뒤, 주방 유리창 너머로 쟁반을 든 주인이 보인다."),
], effects=["give:H07"])
topic("h_p_bowl", H, present="H05", cond=INV, lines=[
    (H, "그 약통요? 사장님 거예요. 선반 맨 위에 두세요. 오늘 보니까 반이나 비었던데… 어제는 꽉 차 있었어요."),
])

# ---------------- trucker
topic("j_pre", J, auto=True, cond="phase=PreIncident", lines=[
    (J, "눈 때문에 꼼짝을 못 하겠네. 손님도 발 묶였어요?"),
    (J, "저 구석 아저씨는 아는 척도 안 하네. 뭐, 기사들이 다 친한 건 아니니까."),
])
topic("j_after", J, auto=True, cond=INV, lines=[
    (J, "죽었다고? 아니… 아까까지 멀쩡했는데."),
    (J, "나 아무것도 몰라요. 진짜로."),
])
topic("j_greet_inv", J, auto=True, once=False, cond=INV + "&flag:topic:j_after", lines=[(J, "또 뭐.")])
topic("j_know", J, "피해자를 아세요?", INV, [
    (J, "노민기? 몰라요. 얼굴만 몇 번 봤나. 트럭 기사들끼리 다 아는 건 아니라고."),
], effects=["give:T_J1"])
topic("j_where", J, "사건 전에 어디 있었어요?", INV, [
    (J, "홀에 있었지. 중간에 화장실 한 번 갔고. 1시 반쯤?"),
])
topic("j_p_notebook", J, present="H02|W5", cond=INV, priority=1, lines=[
    (J, "……빌린 돈 있어요. 삼백. 그래서 모른 척한 거고. 죽은 사람 돈은 안 갚아도 되나 싶어서… 미안합니다."),
    (J, "1시 33분쯤 화장실 창문 너머로 뒷마당에서 뭐가 쿵 하고 쓰러지는 소리가 났어요. 사장 목소리도 들렸고."),
], effects=["give:T_J2"])
topic("j_p_lie", J, present="T_J1|D5", cond=INV + "&has:T_J2", lines=[
    (J, "그래요, 거짓말했어요. 근데 난 홀에 있었다고. 하유진이도 봤을 거예요."),
])

# ---------------- stranger
topic("s_meet", S, auto=True, lines=[
    (S, "또 만났네요."),
    (S, "주문은 기억보다 오래 남아요. 당신 이름으로요."),
    (S, "호텔에서도 그랬잖아요."),
], effects=["flag:met_stranger", "give:T_S1"])
topic("s_again", S, auto=True, once=False, cond="flag:met_stranger", lines=[
    (S, "영수증 확인해 보세요. 당신이 시킨 게 맞는지."),
])
topic("s_who", S, "당신은 누구죠?", "flag:met_stranger", [
    (S, "기록이 비는 자리에 서 있는 사람. 그뿐이에요."),
    (S, "이번엔 7번 테이블이군요."),
])
topic("s_order", S, "제 주문이 바뀌었어요", "flag:met_stranger&has:H01", [
    (S, "누군가 당신 이름으로 마지막 주문을 남겼어요. 기록을 고칠 수 있는 사람이."),
    (S, "그런 사람은 늘 가까이 있죠. 카운터 안쪽에."),
])

# ============================================================ interactions
X = []


def inter(id, prompt, *cases):
    X.append(dict(id=id, prompt=prompt, cases=[dict(cond=c.get("cond", ""), text=c.get("text", ""), doc=c.get("doc", ""),
                                                      sound=c.get("sound", ""), effects=list(c.get("effects", []))) for c in cases]))


inter("i_entrance", "출입문", dict(text="문을 밀어도 눈이 무릎까지 쌓였다. 국도는 끊겼다. 오늘 밤은 여기서 보내야 한다."))
inter("i_menu", "메뉴판",
      dict(cond="phase=Arrival&flag:beat_B01&!flag:ordered", text="해장국, 김치찌개, 라면, 커피. 커피 한 잔이면 충분하다. 주인에게 말하자.", effects=["flag:saw_menu"]),
      dict(text="루멘 다이너 메뉴. 해장국 8,000. 커피 2,000."))
inter("i_my_receipt", "내 테이블 영수증",
      dict(cond="flag:beat_B04&!has:H01", doc="H01", sound="sfx_page", effects=["give:H01", "give:W4"]),
      dict(cond="flag:beat_B04", doc="H01"),
      dict(cond="flag:ordered", text="#0411. 커피 1. 내 영수증이다."),
      dict(text="아직 아무것도 시키지 않았다."))
inter("i_window7", "창밖 보기",
      dict(cond="phase=PreIncident&flag:beat_B03&!flag:beat_B04", text="눈 속으로 뒷마당이 보인다. 냉동창고의 불빛."),
      dict(text="눈이 그칠 기미가 없다. 국도의 가로등이 하나씩 꺼진다."))
inter("i_pos", "POS 단말기",
      dict(cond=INV + "&!has:H04", doc="H04", sound="sfx_page", effects=["give:H04"]),
      dict(cond=INV, doc="H04"),
      dict(text="카운터의 POS. 손님이 만질 물건은 아니다."))
inter("i_printer", "영수증 프린터",
      dict(cond="flag:he1_done", text="프린터가 조용하다. 방금 그 영수증은… 글자가 사라졌다."),
      dict(text="열전사 영수증 프린터. 종이가 조금 삐져나와 있다."))
inter("i_payphone", "공중전화",
      dict(cond=INV, sound="sfx_phone_ring", effects=["deduction"]),
      dict(cond="phase=Ending", text="수화기 너머로 눈 내리는 소리만 들린다."),
      dict(text="동전식 공중전화. 수화기를 들면 잡음이 들린다."))
inter("i_newspaper", "신문 읽기",
      dict(cond="!has:N01", doc="N01", effects=["give:N01"]),
      dict(doc="N01"))
inter("i_table3", "3번 테이블",
      dict(cond=INV, text="노민기의 자리. 반쯤 남은 물컵, 그리고 그릇이 치워진 자국. 냅킨에 '15'라고 적혀 있다."),
      dict(cond="phase=PreIncident&flag:beat_B03", text="노민기가 해장국 앞에서 고개를 떨구고 있다. 졸고 있다."),
      dict(text="창가 3번 테이블. 비어 있다."))
inter("i_sink", "설거지통",
      dict(cond=INV + "&!has:H05", text="설거지통 맨 아래 그릇. 바닥에 녹다 만 흰 가루가 눌어붙어 있다. 쓴 냄새.", effects=["give:H05"]),
      dict(cond=INV, text="3번 테이블의 그릇. 가루는 그대로다."),
      dict(text="주방 설거지통. 직원 구역이다."))
inter("i_shelf_med", "주방 선반",
      dict(cond=INV, text="수면 유도제 통. 뚜껑이 열려 있고 절반이 비어 있다."),
      dict(text="조미료 통들 사이에 약통 하나."))
inter("i_backdoor", "뒷문",
      dict(cond=INV + "&!has:H06", text="눈 위에 두 사람의 발자국이 냉동창고로 갔고, 한 사람의 발자국만 돌아왔다. 눈이 곧 덮을 것이다.", effects=["give:H06"]),
      dict(cond=INV, text="발자국이 눈에 묻혀 간다."),
      dict(cond="phase=PreIncident&flag:beat_B04", text="뒷문이 반쯤 열려 있다. 찬 바람. 눈 위에 발자국."),
      dict(text="주방 뒷문. '직원 전용'."))
inter("i_freezer_door", "냉동창고 문",
      dict(cond=INV + "&!has:H03", doc="H03", effects=["give:H03"]),
      dict(cond=INV, doc="H03"),
      dict(cond="phase=PreIncident&flag:beat_B04", text="냉동창고. 문이 안에서 잠겨 있다. …안에서 뭔가 부딪히는 소리가 났다가 멎었다.", sound="sfx_door_locked", effects=["give:W3"]),
      dict(text="냉동창고. 잠겨 있다.", sound="sfx_door_locked"))
inter("i_body", "시신 살펴보기",
      dict(cond="!has:H00", text="노민기. 상자 사이에 웅크린 채 숨져 있다. 외상은 없다. 입가에 비닐 자국.", effects=["give:H00"]),
      dict(text="더는 움직이지 않는다. 경찰이 올 때까지 손대지 말자."))
inter("i_truck_victim", "피해자의 트럭",
      dict(cond=INV + "&!has:H02", doc="H02", effects=["give:H02"]),
      dict(cond=INV, doc="H02"),
      dict(text="앞마당의 냉동탑차. 시동이 꺼져 있다. 눈이 보닛을 덮었다."))
inter("i_truck_trucker", "정도훈의 트럭", dict(text="조수석에 서류 봉투. '차용증 — 노민기'라고 적힌 모서리가 보인다.", effects=["flag:saw_iou"]))
inter("i_office_door", "사무실 문", dict(text="'관계자 외 출입 금지'. 잠겨 있지 않다.", effects=["flag:office_open"]))
inter("i_safe", "사무실 금고",
      dict(cond=INV + "&!has:H08", doc="H08", sound="sfx_stinger", effects=["give:H08"]),
      dict(cond=INV, doc="H08"),
      dict(text="오래된 금고. 손잡이가 반쯤 돌아가 있다. 열려 있다."))
inter("i_ledger", "장부", dict(text="월별 매출 장부. 매달 15일 '잡비 30만'이 25년치 이어진다."))
inter("i_photo", "개업 사진 보기",
      dict(cond="flag:photo_changed&!has:H09", sound="sfx_stinger", doc="H09", effects=["give:H09"]),
      dict(cond="flag:photo_changed", doc="H09"),
      dict(text="1999년 개업 기념 사진. 세 사람. 젊은 주인과 그의 아버지, 그리고 노민기.", effects=["flag:saw_photo"]))
inter("i_seat7", "자리에서 눈 붙이기",
      dict(cond="phase=PreIncident&flag:beat_B04", effects=["rest"]),
      dict(cond="phase=PreIncident", text="아직 잠이 오지 않는다. 식당을 조금 더 둘러보자."),
      dict(text="지금은 잠을 잘 상황이 아니다."))
inter("i_restroom", "화장실", dict(text="작은 창문이 뒷마당 쪽으로 나 있다. 창틀에 눈이 쌓였다."))
inter("i_jukebox", "주크박스", dict(text="오래된 주크박스. 동전을 넣어도 같은 노래만 나온다고 한다."))
inter("i_tv", "TV", dict(text="폭설 특보. '국도 7호선 전면 통제'."))
inter("i_kitchen_newdoor", "주문표 묶음",
      dict(cond="!has:H10", doc="H10", sound="sfx_whisper", effects=["give:H10"]),
      dict(doc="H10"))
inter("i_last_receipt", "영수증 확인",
      dict(text="프린터가 토해 낸 마지막 영수증. 7번 테이블. 방문 기록이 수정되었습니다.", sound="sfx_page", effects=["end"]))

# ============================================================ deductions / hints / verdict
deductions = [
    dict(id="d1", a=["T_O1"], b=["W3", "H06", "T_J2", "T_H2"], result="D1"),
    dict(id="d2", a=["H01", "W4"], b=["H04"], result="D2"),
    dict(id="d3", a=["H02", "N01", "W5"], b=["H08"], result="D3"),
    dict(id="d4", a=["H05"], b=["W2", "H07", "T_H2"], result="D4"),
    dict(id="d5", a=["T_J1"], b=["H02", "T_J2"], result="D5"),
]
hints = [
    dict(cond="phase=Arrival&!flag:beat_B01", text="자리에 앉자. 주인이 인사를 건넬 것이다."),
    dict(cond="phase=Arrival", text="메뉴판을 보고 주인에게 커피를 주문하자."),
    dict(cond="phase=PreIncident&!flag:beat_B03", text="식당을 둘러보자. 카운터 근처에서는 주방 뒤 소리가 들린다."),
    dict(cond="phase=PreIncident&!flag:beat_B04", text="창가 자리에서 뒷마당을 볼 수 있다. 홀의 움직임도 지켜보자."),
    dict(cond="phase=PreIncident", text="내 테이블의 영수증을 확인해 보자. 그리고 자리에서 눈을 붙일 수 있다."),
    dict(cond="phase=Incident", text="비명이 들린 뒷마당 냉동창고로 가 보자."),
    dict(cond=INV + "&!has:H00", text="냉동창고 안을 조사하자."),
    dict(cond=INV + "&!has:T_O1", text="주인에게 노민기가 언제 나갔는지 물어보자."),
    dict(cond=INV + "&!has:H04", text="카운터의 POS에서 주문 변경 기록을 볼 수 있다."),
    dict(cond=INV + "&!has:H05", text="주방 설거지통을 살펴보자. 3번 테이블의 그릇."),
    dict(cond=INV + "&!has:H07", text="하유진에게 휴대폰 사진을 보여 달라고 하자."),
    dict(cond=INV + "&has:H07&!has:T_H2", text="사진을 하유진에게 '증거 제시'해 보자."),
    dict(cond=INV + "&!has:H02", text="앞마당 피해자의 트럭을 조사하자."),
    dict(cond=INV + "&has:H02&!has:T_J2", text="수첩을 정도훈에게 제시해 보자."),
    dict(cond=INV + "&!has:H08", text="주인 사무실의 금고가 열려 있다."),
    dict(cond=INV + "&!has:D1", text="수사 노트에서 주인의 진술(T_O1)을 고르고 모순되는 기록과 '연결하기'."),
    dict(cond=INV + "&!has:D3", text="피해자의 수첩과 계약서 증인란을 연결해 보자."),
    dict(cond=INV, text="단서가 모였다. 카운터의 공중전화로 최종 추리를 제출하자."),
    dict(cond="phase=Ending", text="카운터로 가자."),
]
verdictChoices = [
    dict(id="culprit", title="노민기를 죽인 사람은 누구인가?", options=[
        dict(id="owner", label="서지완 — 식당 주인"), dict(id="parttime", label="하유진 — 아르바이트생"),
        dict(id="trucker", label="정도훈 — 트럭 기사"), dict(id="stranger", label="이현 — 구석 자리의 손님")]),
    dict(id="motive", title="범행 동기는 무엇인가?", options=[
        dict(id="coverup", label="아버지의 98년 위조와 25년간의 입막음이 드러나는 것을 막기 위해"),
        dict(id="debt", label="빌린 돈을 갚지 않기 위해"),
        dict(id="insult", label="모욕에 대한 분노"),
        dict(id="none", label="동기 없는 우발적 사고")]),
    dict(id="method", title="범행 수법은 무엇인가?", options=[
        dict(id="sedate", label="해장국에 수면제를 타고 냉동창고에서 질식시켰다"),
        dict(id="blunt", label="둔기로 내리쳤다"),
        dict(id="poison", label="독극물을 먹였다"),
        dict(id="freeze", label="냉동창고에 가두어 동사시켰다")]),
]
answer = dict(culprit="owner", motive="coverup", method="sedate",
              keyEvidence=["H04", "H05", "H07", "T_H2", "W3", "H06", "D1", "D2", "D4"])
coreItems = ["W1", "W3", "W4", "H00", "H01", "H02", "H03", "H04", "H05", "H06", "H07", "H08", "T_O1", "T_H2", "T_J2", "D1", "D3"]
truth = ("노민기는 1998년 호텔 루멘 매매계약서 위조의 증인이었다. 25년 동안 매달 15일, 중개인이었던 서지완의 아버지와 그 아들에게서 봉투를 받아 왔다. 호텔이 문을 닫고 봉투가 끊기자, 그는 식당 주인에게 아버지의 일을 폭로하겠다고 압박했다.\n\n"
         "01:12 노민기가 주문한 해장국에 서지완은 수면제를 탔고, 01:18 직접 그릇을 날랐다. 01:25 졸고 있는 그를 부축해 뒷문으로 데리고 나갔고, 01:40 냉동창고에서 비닐로 질식시켰다.\n\n"
         "01:52 POS에서 노민기의 마지막 주문을 당신의 테이블로 옮기고 영수증을 재발행했다. 피해자의 마지막 기록을 다른 손님의 것으로 만들기 위해.\n\n"
         "그러나 눈 위의 발자국이, 아르바이트생의 사진이, 그리고 당신의 영수증이 그것을 기억하고 있었다.")
endings = [
    dict(id="correct", title="진실 복원", text=truth),
    dict(id="partial", title="불완전한 복원",
         text="범인은 맞혔다. 하지만 이야기의 일부가 어긋나 있다.\n\n" + truth + "\n\n<color=#D6AB5C>틀린 항목을 다시 확인하고 추리를 다시 제출할 수 있다.</color>"),
    dict(id="wrong", title="잘못된 기록",
         text="당신의 추리는 기록되었다. 그러나 프린터는 멈추지 않았다.\n\n누군가는 여전히 거짓말을 하고 있다. 마지막 주문이 '누구의 테이블'이었는지 다시 확인해 보자.\n\n<color=#D6AB5C>수사를 계속하거나 다시 추리할 수 있다.</color>"),
    dict(id="stranger", title="기록에 없는 사람",
         text="이현은 커피잔을 내려놓았다.\n\"주문하지 않은 사람은 아무것도 남길 수 없어요. …주문을 고칠 수 있는 사람이라면 몰라도.\"\n\n<color=#D6AB5C>이 사건의 범인은 기록 속에 있다. 다시 추리할 수 있다.</color>"),
    dict(id="collapse", title="기록 붕괴",
         text="세 번의 추리가 모두 기록과 어긋났다.\n눈이 그치기 전에 진실을 복원하지 못했다.\n루멘 다이너의 기록은 '그들'의 방식으로 확정되었다.\n\n— 노민기는 01:20에 트럭으로 돌아갔다. 해장국은 7번 테이블의 주문이었다."),
]

# board images (thumbnails to be generated: thumb2_*)
IMG = {"H00": "thumb2_H00", "H01": "thumb2_H01", "H02": "thumb2_H02", "H03": "thumb2_H03", "H04": "thumb2_H04", "H05": "thumb2_H05",
       "H06": "thumb2_H06", "H07": "thumb2_H07", "H08": "thumb2_H08", "H09": "thumb2_H09", "H10": "thumb2_H10", "N01": "thumb2_N01"}
for it in items:
    if it["id"] in IMG:
        it["image"] = IMG[it["id"]]
    elif it["type"] == "testimony":
        it["image"] = "portrait_" + it["person"]


def TL(item, person, t, place, kind="fact", t2="", note=""):
    return dict(item=item, person=person, t=t, t2=t2, place=place, kind=kind, note=note)


timeline = [
    TL("", "player", "00:40", "7번 테이블 · 도착"),
    TL("W1", "victim", "00:48", "주방 뒤 · 주인과 언쟁", "witness"),
    TL("W1", "owner", "00:48", "주방 뒤 · 노민기와 언쟁", "witness"),
    TL("T_H1", "parttime", "01:00", "3번 테이블 물 서빙"),
    TL("T_J1", "trucker", "01:00", "홀", "claim", "02:00", "본인 진술"),
    TL("H04", "victim", "01:12", "해장국 주문 #0417 (POS)"),
    TL("T_H1", "parttime", "01:00", "주방", "claim", "01:30", "본인 진술"),
    TL("T_H2", "parttime", "01:15", "뒷골목 · 흡연", "fact", "01:25"),
    TL("W2", "owner", "01:18", "3번 테이블 · 직접 서빙", "witness"),
    TL("H07", "owner", "01:17", "쟁반을 들고 홀로 (사진)"),
    TL("T_O1", "owner", "01:20", "주방·카운터", "claim", "02:05", "본인 진술"),
    TL("T_O1", "victim", "01:20", "트럭으로 귀가 (주인 주장)", "claim", "01:20", "주인 진술"),
    TL("W3", "owner", "01:25", "뒷문 → 뒷마당", "witness"),
    TL("W3", "victim", "01:25", "부축되어 뒷문으로", "witness"),
    TL("T_J2", "trucker", "01:33", "화장실 · 뒷마당 소리"),
    TL("T_J2", "owner", "01:33", "뒷마당 · 목소리"),
    TL("H00", "victim", "01:40", "사망 추정 시각"),
    TL("H03", "owner", "01:30", "온도 기록지 교체", "fact", "01:50"),
    TL("H04", "owner", "01:52", "POS · #0417 테이블 변경"),
    TL("W6", "owner", "01:52", "카운터 · 영수증 재발행", "witness"),
    TL("phase", "player", "01:55", "7번 테이블 · 휴식", "fact", "02:15"),
    TL("", "parttime", "02:05", "냉동창고 문 잠김 발견"),
]

data = dict(caseId="ep02", title="마지막 주문", subtitle="루멘 다이너",
            introText="폭설로 끊긴 국도.\n24시간 불이 꺼지지 않는다는 식당.\n\n<size=48>\"주문은 기억보다 오래 남아요.\"</size>",
            items=items, npcs=npcs, topics=T, interactions=X, deductions=deductions, hints=hints,
            verdictChoices=verdictChoices, answer=answer, coreItems=coreItems, endings=endings, truthText=truth, timeline=timeline)

for it in items:
    for k in ("summary", "detail", "time", "person", "image"):
        it.setdefault(k, "")

# ============================================================ validation (identical to EP.01)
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
