"""EP.03 「마지막 상영」 case data → Assets/_Project/Resources/Data/case_ep03.json (same schema/validation as EP.01/02).
Design: Docs/12_EP03_사건설계_초안.md (project). Lumen Cinema, closing night, 22:10 → 01:30."""
import json, os, re, sys

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Resources", "Data", "case_ep03.json")


def L(s, t):
    return {"s": s, "t": t}


# ============================================================ items
items = [
    # ---- physical evidence
    dict(id="H00", type="evidence", title="피해자의 상태", person="victim", time="23:05",
         summary="백도현은 영사실 바닥, 영사기 뒤에 쓰러져 있다. 측두부에 충격 흔적. 보관함 모서리에 피.",
         detail="아세테이트 보관함의 철제 모서리에 혈흔과 머리카락. 밀려 넘어지며 부딪힌 자세다.\n영사기는 아직 돌아간다 — 릴이 루프로 걸려 있다. 쓰러진 뒤 누군가 세팅했다."),
    dict(id="H01", type="evidence", title="끊어진 필름 끝 20프레임", person="victim",
         summary="영사실 바닥의 필름 조각. 1998년, 계약서를 든 젊은 백도현이 카메라를 본다. 자막: '증인은 나였다'.",
         detail="16mm. 손으로 잘린 끝.\n프레임 속 책상 위에 '호텔 루멘 매매계약서'. 서명란 셋 — 매도인, 중개인, 그리고 '매수인 대리'.\n마지막 프레임: \"이 필름은 폐관일 밤에 건다. — 백\""),
    dict(id="H02", type="evidence", title="7열 7번 티켓 두 장", person="owner", time="22:10",
         summary="내 주머니의 티켓과 매표소 폐기함의 티켓. 같은 좌석, 같은 회차. 발권 시각만 다르다 — 하나는 오늘, 하나는 1999년.",
         detail="[루멘 시네마 · 3회차 · 7열 7번]\n발권 22:08 (오늘)\n\n[루멘 시네마 · 3회차 · 7열 7번]\n발권 1999. 3. 2. 22:08\n\n같은 번호. 같은 자리. 나는 이 극장에 처음 왔다."),
    dict(id="H03", type="evidence", title="영사 일지", person="owner", time="23:00",
         summary="영사실 책상의 일지. 23:00 교대란 '윤' 서명 — 획이 다르고 잉크가 번지지 않았다.",
         detail="[영사 일지 · 11월 23일]\n18:30  1회차  백\n20:40  2회차  백\n23:00  교대   윤  ← 다른 획\n23:30  3회차  (공란)\n\n백도현은 교대한 적이 없다. 교대한 것처럼 만들어졌다."),
    dict(id="H04", type="evidence", title="상영 시간표 보드", person="owner", time="23:20",
         summary="로비 화이트보드. 3회차(23:30) 제목이 지워져 있다. 다른 회차는 그대로다.",
         detail="18:30  〈마지막 열차〉\n20:40  〈겨울의 손님〉\n23:30  ________  ← 지운 자국\n\n폐관일 마지막 상영의 제목만 사라졌다."),
    dict(id="H05", type="evidence", title="지워진 글자의 흔적", person="owner", time="23:20",
         summary="손전등을 비스듬히 비추니 보드에 눌린 자국이 남아 있다: '증언 — 1998'.",
         detail="마커 자국은 지워도 눌린 선이 남는다.\n〈증언 — 1998〉 · 상영 23:30 · 영사 백도현\n\n지운 사람은 마지막 상영이 무엇인지 알고 있었다."),
    dict(id="H06", type="evidence", title="릴 캔 라벨", person="victim", time="22:35",
         summary="영사실 보관함 뒤에 밀어 넣어진 릴 캔. 라벨: '백도현 · 개인 · 폐관일 상영'. 안은 비어 있다.",
         detail="캔은 숨겨졌고 필름은 빠져 있다. 바닥의 20프레임이 이 캔의 끝이다.\n나머지 릴은 어디로 갔는가 — 영사기에 걸린 루프 필름 밑에 감겨 있다."),
    dict(id="H07", type="evidence", title="고태성의 녹음기", person="critic", time="23:12",
         summary="평론가의 녹음기. 23:12 — 둔탁한 '쿵', 그리고 계단을 내려오는 구두 소리. 그는 그때 2층 복도에 있었다.",
         detail="[REC 23:11:40]\n(영사기 소리) … (쿵) … (잠시 정적) … (또각, 또각 — 여성용 구두, 계단) … (고태성의 숨소리)\n\n\"폐관 기사에 쓰려고요. 2층엔 안 갔다는 건… 거짓말이었어요.\""),
    dict(id="H08", type="evidence", title="1998년 계약서 '매수인 대리' 서명 사본", person="owner",
         summary="매표소 금고 속 서류. 호텔 루멘 매매계약서의 매수인 대리란 — '백도현'의 서명. 매수인은 당시 열일곱 살이었다.",
         detail="호텔 루멘 부동산 매매계약서 (1998. 11. 3.) 사본\n매수인 대리: 백 도 현 (서명)\n매수인: 윤 ○ ○ (만 17세)\n\n미성년 상속인의 이름으로 사들인 건물. 대리 서명을 해 준 영사기사. 그 돈으로 산 극장."),
    dict(id="H09", type="evidence", title="개관 기념 사진 (1999)", person="stranger",
         summary="로비 벽의 개관 사진. 처음엔 네 명이었다. 지금은 다섯 명이다.",
         detail="사진 오른쪽 끝, 검은 코트의 그 사람. 1999년의 사진인데 지금과 같은 얼굴.\n호텔에서도, 식당에서도 그를 봤다."),
    dict(id="H10", type="world", title="상영된 적 없는 필름 릴", person="stranger",
         summary="새로 생긴 영사실 뒷문 안. 릴 캔이 선반 가득. 라벨은 전부 '방문자' — 1987, 1998, 2009, 오늘.",
         detail="[릴 캔 라벨]\n방문자 — 1987. 호텔\n방문자 — 1998. 호텔\n방문자 — 2009. 식당\n방문자 — 오늘. 극장\n\n맨 끝 캔: 방문자 — (날짜 공란). 라벨의 글씨는 내 손글씨다."),
    dict(id="N01", type="evidence", title="지역 신문 — 루멘 시네마 폐관", person="victim",
         summary="로비 거치대의 신문. 폐관 기사와 함께 '호텔·식당·극장 세 건물의 1998년 매수 자금 재조사'.",
         detail="〈읍내 유일 극장 루멘 시네마, 27년 만에 문 닫는다〉\n\n…한편 수사 당국은 호텔 루멘 매매계약서 위조 의혹과 관련해 당시 서명자들을 찾고 있다. 극장 측은 \"무관하다\"고 밝혔다…"),
    # ---- testimony
    dict(id="T_O1", type="testimony", title="윤세라: \"백 기사님은 23시에 교대하고 퇴근했어요\"", person="owner", time="23:00",
         summary="윤세라는 백도현이 23:00 교대 뒤 집에 갔고, 3회차는 자기가 영사실에서 걸었다고 말한다.",
         detail="\"폐관일이라 일찍 들어가시라고 했어요. 23시에 교대하고 제가 3회차를 걸었죠.\"\n\"영사실 문은… 제가 내려올 때 잠갔고요.\""),
    dict(id="T_C1", type="testimony", title="임정옥: \"22시 35분, 릴 캔을 들고 올라가셨어\"", person="cleaner", time="22:35",
         summary="임정옥은 22:35 2층 복도에서 백도현이 릴 캔을 들고 영사실로 들어가는 것을 봤다.",
         detail="\"폐관이라고 당신 필름을 건다데? 그 양반 그거 30년 찍었어. 오늘 밤 마지막으로 건다고.\"\n\"세라 아가씨가 싫어할 텐데… 그렇게 생각했지.\""),
    dict(id="T_C2", type="testimony", title="임정옥: \"시간표를 지운 건 아가씨야\"", person="cleaner", time="23:20",
         summary="눌린 자국을 보이자 임정옥이 말했다. 23:20쯤 윤세라가 보드를 지우는 걸 봤다. 그리고 손이 떨리고 있었다.",
         detail="\"23시 20분쯤. 아가씨가 보드를 지우고 있더라고. 손이 그렇게 떨리는 건 처음 봤어.\"\n\"그 전에 2층에서 내려왔어. 구두 소리로 알아.\""),
    dict(id="T_G1", type="testimony", title="고태성: \"2층엔 간 적 없어요\"", person="critic", time="23:00",
         summary="고태성은 2회차 뒤 로비와 화장실에만 있었다고 말한다.",
         detail="\"폐관 기사 쓰러 온 겁니다. 2층? 관계자 외 출입금지라면서요. 안 갔어요.\""),
    dict(id="T_G2", type="testimony", title="고태성: \"23시 12분, 쿵 — 그리고 구두 소리\"", person="critic", time="23:12",
         summary="녹음기를 보이자 인정했다. 영사실을 몰래 찍으려고 2층 복도에 있었고, 23:12 '쿵' 소리 뒤 여자 구두 소리가 계단을 내려갔다.",
         detail="\"…기사에 영사실 사진이 필요했어요. 문 앞까지 갔는데 안에서 쿵 소리가 나서 숨었죠.\"\n\"잠시 뒤 문이 열리고 구두 소리가 계단으로 내려갔어요. 여자 구두. 그 집 딸이 신는 거.\""),
    dict(id="T_S1", type="testimony", title="이현: \"상영은 끝나도 필름은 남아요\"", person="stranger",
         summary="뒷줄 가운데의 관객. 티켓이 없다.",
         detail="\"상영은 끝나도 필름은 남아요. 당신이 나온 장면도요.\"\n\"호텔에서도, 식당에서도… 당신은 늘 기록을 고치는 사람 옆에 앉아 있었죠.\""),
    # ---- experience
    dict(id="W1", type="experience", title="목격: 백도현과 윤세라의 언쟁", person="owner", time="22:20",
         summary="22:20, 로비에서 백도현이 \"오늘 밤 걸 거다\"라고 했고 윤세라가 막았다.",
         detail="백도현: \"오늘 밤 건다. 30년을 기다렸어.\"\n윤세라: \"기사님, 그건 우리 집을 부수는 거예요.\""),
    dict(id="W2", type="experience", title="경험: 제목 없는 마지막 상영", person="", time="23:30",
         summary="23:30 마지막 상영이 시작됐다. 스크린에 제목이 없었고, 화면 속 객석의 7열 7번 — 내 자리가 비어 있었다.",
         detail="영화 속 극장은 이 극장이었다. 내가 앉은 자리만 비어 있었다."),
    dict(id="W3", type="experience", title="목격: 시간표를 고치는 윤세라", person="owner", time="23:20",
         summary="23:20, 윤세라가 로비 보드의 3회차 제목을 지웠다.",
         detail="지우개를 든 손이 떨리고 있었다."),
    dict(id="W4", type="experience", title="기억: 나는 이 극장에 처음 왔다", person="", time="22:10",
         summary="처음 온 극장이다. 그런데 7열 7번 티켓이 1999년에도 발권되어 있었다.",
         detail="호텔의 체크인 기록, 식당의 주문표 — 그리고 극장의 티켓."),
    dict(id="W5", type="experience", title="목격: \"1998\"", person="victim", time="22:20",
         summary="백도현은 윤세라에게 '1998'을 말했다.",
         detail="\"98년 일을 이제는 보여 줘야지.\" — 영화 제목이 아니라 고백처럼 들렸다."),
    # ---- deductions
    dict(id="D1", type="deduction", title="추론: '23시 퇴근'은 거짓이다", person="owner",
         summary="백도현은 영사실에서 죽었고, 23:12 영사실에서 나온 구두 소리는 여자의 것이었다. 교대 서명은 위조됐다.",
         detail="23:00에 교대한 사람은 없다. 영사실에 있었던 사람은 백도현과, 그를 밀친 사람뿐이다."),
    dict(id="D2", type="deduction", title="추론: 마지막 회차의 제목을 지운 사람", person="owner",
         summary="보드의 눌린 자국은 '증언 — 1998'. 그것을 지울 이유가 있는 사람은 그 증언이 무엇인지 아는 사람이다.",
         detail="매표소 권한과 동기를 모두 가진 사람은 한 명이다."),
    dict(id="D3", type="deduction", title="추론: 백도현은 1998년의 증언을 상영하려 했다", person="victim",
         summary="필름의 마지막 프레임과 계약서의 '매수인 대리' 서명. 그는 자기가 한 일을 폐관일 밤 스크린에 걸려 했다.",
         detail="극장은 그 서명으로 산 건물이다. 상영되면 건물도, 보상금도 사라진다."),
    dict(id="D4", type="deduction", title="추론: 릴은 영사실에서 숨겨졌다", person="owner",
         summary="22:35 백도현이 직접 들고 올라간 릴 캔은 비어 있고, 필름은 영사기의 루프 밑에 감겨 있다.",
         detail="범인은 영사기를 다룰 줄 아는 사람이다. 이 극장에서 그건 두 명뿐이었다 — 그리고 한 명은 죽었다."),
    dict(id="D5", type="deduction", title="추론: 고태성은 거짓말을 했다 — 하지만", person="critic",
         summary="고태성은 영사실을 몰래 찍으려고 2층에 있었다. 그의 거짓말은 취재 욕심 때문이고, 녹음이 그의 알리바이다.",
         detail="그는 소리를 들은 사람이지 낸 사람이 아니다."),
]

# ============================================================ npcs
npcs = [
    dict(id="owner", name="윤세라", role="루멘 시네마 · 매표 · 영사", age="37세", presentDefault="그건… 잘 모르겠어요.",
         profile="극장주의 딸. 아버지가 쓰러진 뒤 혼자 극장을 지켰고, 오늘 폐관 절차를 마무리한다.\n차분하지만 손끝이 자주 떨린다."),
    dict(id="cleaner", name="임정옥", role="청소원", age="61세", presentDefault="그거는 내가 잘 몰라.",
         profile="개관 때부터 일했다. 백도현과는 27년 동료. 말이 많고, 윤 씨 집안 눈치를 본다."),
    dict(id="critic", name="고태성", role="영화평론가 · 폐관 기사 취재", age="45세", presentDefault="그걸 왜 나한테 묻죠.",
         profile="냉소적이고 녹음기를 손에서 놓지 않는다. 2층엔 간 적 없다고 한다."),
    dict(id="stranger", name="이현", role="뒷줄 가운데의 관객", age="29세(?)", presentDefault="당신이 더 잘 알잖아요.",
         profile="티켓이 없다. 언제 들어왔는지 아무도 모른다.\n호텔에서도, 식당에서도 본 얼굴."),
    dict(id="victim", name="백도현", role="피해자 · 영사기사", age="63세", presentDefault="…",
         profile="30년차 영사기사. 1998년 호텔 루멘 매매계약서의 '매수인 대리' 서명자. 폐관일 밤, 자기 필름을 걸려 했다."),
]

# ============================================================ topics
T = []


def topic(id, npc, label="", cond="", lines=(), effects=(), auto=False, once=True, present="", priority=0):
    T.append(dict(id=id, npc=npc, label=label, cond=cond, auto=auto, once=once, present=present, priority=priority,
                  lines=[L(*x) for x in lines], effects=list(effects)))


O, C, G, S = "owner", "cleaner", "critic", "stranger"
INV = "phase>=Investigation"

# ---------------- owner (box office)
topic("o_welcome", O, auto=True, cond="phase=Arrival", lines=[
    (O, "어서 오세요. 티켓… 7열 7번이시네요. 3회차는 23시 30분이에요."),
    ("narr", "매표소 유리 너머, 폐관 안내문. '27년 동안 감사했습니다.'"),
    (O, "2회차가 아직 상영 중이라 로비에서 기다리셔야 해요. 매점은 닫았고요."),
], effects=["beat:B01"])
topic("o_greet_pre", O, auto=True, once=False, cond="phase=PreIncident", lines=[(O, "곧 들어가실 수 있어요.")])
topic("o_cinema", O, "이 극장에 대해", "phase=PreIncident", [
    (O, "아버지가 99년에 열었어요. 읍내에 하나뿐인 극장이었죠."),
    (O, "호텔 루멘… 아세요? 거기 사장님이 아버지 친구셨어요. 이제 다 문을 닫네요."),
])
topic("o_projectionist", O, "아까 그분은 누구죠?", "phase=PreIncident&has:W1", [
    (O, "백 기사님요. 개관 때부터 영사를 봐 주셨어요. 오늘이 마지막 근무라 좀… 감정적이시죠."),
    (O, "별일 아니에요. 마지막 회차에 뭘 걸지 얘기한 거예요."),
])
topic("o_last", O, "마지막 상영은 무슨 영화죠?", "phase=PreIncident&flag:beat_B04", [
    (O, "…고전 재상영이에요. 제목은 보드에 적어 둘게요."),
    ("narr", "보드의 3회차 칸은 지워져 있다."),
])
topic("o_stranger", O, "뒷줄의 관객", "flag:met_stranger", [
    (O, "뒷줄 가운데요? …오늘 발권한 좌석엔 없는데요."),
    (O, "폐관일이라 그냥 두세요. 누구든 마지막 영화는 봐야죠."),
])
topic("o_after", O, auto=True, cond=INV, lines=[
    (O, "백 기사님이… 영사실에서… 저는 23시에 교대하고 내려왔는데."),
    (O, "경찰은 한 시간 뒤에 온대요. 읍내 길이 공사 중이라."),
], effects=["give:T_O1"])
topic("o_greet_inv", O, auto=True, once=False, cond=INV + "&flag:topic:o_after", lines=[(O, "…물어보세요.")])
topic("o_alibi", O, "23시 이후에 어디 있었죠?", INV, [
    (O, "매표소요. 3회차 손님 정산하고, 보드 정리하고."),
    (O, "영사실엔 23시 교대 때 잠깐 올라갔을 뿐이에요."),
])
topic("o_victim", O, "피해자에 대해", INV, [
    (O, "아버지 친구이자 직원이었어요. 요즘… 옛날 얘기를 자꾸 하셨어요. 98년 얘기."),
    (O, "저는 그때 열일곱이었어요. 아무것도 몰라요."),
])
topic("o_board", O, "시간표 보드", INV, [
    (O, "3회차요? 폐관이라 재상영이었어요. 제목은… 제가 안 적었나 봐요."),
])
topic("o_p_board", O, present="H04|H05|W3|D2", cond=INV, priority=1, lines=[
    (O, "……"),
    (O, "〈증언〉. 백 기사님이 직접 찍은 필름이에요. 그걸 오늘 밤 걸겠다고 하셨어요."),
    (O, "그래서 지웠어요. 상영은 안 됐으니까. 그게 다예요."),
], effects=["flag:o_board_admitted"])
topic("o_p_log", O, present="H03|D1", cond=INV, lines=[
    (O, "제 서명 맞아요. 23시에 교대했으니까요."),
    ("narr", "일지의 '윤'은 매표소 서류의 서명과 획이 다르다."),
    (O, "…급해서 그랬나 봐요."),
], effects=["flag:o_alibi_shaken"])
topic("o_p_sound", O, present="T_G2|H07", cond=INV, lines=[
    (O, "구두 소리요? 2층엔 저 말고도… 임 여사님도 올라가시잖아요."),
    (O, "23시 12분이면 전 매표소에 있었어요. 아무도 못 봤겠지만."),
])
topic("o_p_film", O, present="H01|H06|D3|D4", cond=INV, lines=[
    (O, "그 필름은… 상영되면 이 건물이 어떻게 샀는지 다 나와요. 아버지가 백 기사님께 대리 서명을 부탁한 것도요."),
    (O, "저는 그걸 막고 싶었을 뿐이에요. 막고 싶었을 뿐이라고요."),
])
topic("o_p_contract", O, present="H08|H02", cond=INV, lines=[
    (O, "…그 서류를 어디서."),
    (O, "열일곱 살이 건물을 살 수는 없죠. 그래서 백 기사님이 대신 서명했어요. 아버지 부탁으로."),
])

# ---------------- cleaner (lobby / 2F corridor)
topic("c_pre", C, auto=True, cond="phase=PreIncident", lines=[
    (C, "손님, 폐관일에 와 줘서 고마워요. 나 여기서 27년 쓸고 닦았어."),
    (C, "백 기사 양반이 오늘 뭘 건다는데… 세라 아가씨 얼굴이 하얗더라고."),
])
topic("c_pre_owner", C, "윤세라 씨는 어떤 분이에요?", "phase=PreIncident", [
    (C, "착해. 아버지 쓰러지고 혼자 다 했어. 근데 그 집안 돈 얘기만 나오면 입을 다물어."),
])
topic("c_after", C, auto=True, cond=INV, lines=[
    (C, "세상에, 세상에… 백 기사가… 영사실 바닥에…"),
    (C, "나는 2층 화장실 청소하다가 비명 소리 듣고… 아니, 내가 질렀지. 문을 열었더니."),
])
topic("c_greet_inv", C, auto=True, once=False, cond=INV + "&flag:topic:c_after", lines=[(C, "…뭐, 물어봐요.")])
topic("c_saw", C, "사건 전에 뭘 봤어요?", INV, [
    (C, "글쎄… 2회차 끝나고 로비 닦고, 2층 올라가고. 그게 다야."),
    ("narr", "그녀는 2층 복도 쪽을 보지 않으려 한다."),
])
topic("c_p_photo", C, present="H09|N01", cond=INV, priority=1, lines=[
    (C, "…신문까지 났으니 말하지. 22시 35분에 백 기사가 릴 캔을 들고 영사실로 올라갔어."),
    (C, "자기 필름이라고. 30년 찍은 거라고. 오늘 밤이 마지막이라고."),
], effects=["give:T_C1"])
topic("c_p_board", C, present="H05|W3|D2", cond=INV, lines=[
    (C, "그래… 23시 20분쯤, 세라 아가씨가 보드를 지우고 있었어. 손이 막 떨리더라고."),
    (C, "그 전에 2층에서 내려왔어. 구두 소리로 알지. 27년 들었는데."),
], effects=["give:T_C2"])
topic("c_p_log", C, present="H03", cond=INV, lines=[
    (C, "백 기사는 교대 같은 거 안 해. 3회차까지 자기가 다 걸어. 폐관일엔 더더욱."),
])

# ---------------- critic (lobby bench)
topic("g_pre", G, auto=True, cond="phase=PreIncident", lines=[
    (G, "폐관 기사 쓰러 왔습니다. 27년 된 단관 극장… 요즘 흔치 않죠."),
    (G, "마지막 회차 제목이 안 적혀 있던데요. 재미있지 않습니까."),
])
topic("g_after", G, auto=True, cond=INV, lines=[
    (G, "…기사가 커졌군요. 폐관이 아니라 사건이라."),
    (G, "저는 2회차 끝나고 로비랑 화장실에만 있었어요. 2층은 관계자 외 출입금지잖아요."),
], effects=["give:T_G1"])
topic("g_greet_inv", G, auto=True, once=False, cond=INV + "&flag:topic:g_after", lines=[(G, "또 뭡니까.")])
topic("g_victim", G, "피해자를 아세요?", INV, [
    (G, "인터뷰를 요청했었어요. '98년 일을 다 얘기하겠다'더군요. 폐관일 밤에."),
    (G, "무슨 일인지는 못 들었어요. 들을 뻔했죠."),
])
topic("g_where", G, "23시 전후에 어디 있었어요?", INV, [
    (G, "화장실요. 그리고 로비 벤치. 녹음기 정리하고 있었어요."),
])
topic("g_recorder", G, "녹음기를 들어볼 수 있을까요?", INV + "&!has:H07", [
    (G, "…취재 자료인데. 뭐, 폐관 기사보다 큰 기사가 됐으니까."),
    ("narr", "23:11:40 — 영사기 소리, 쿵, 정적, 그리고 계단을 내려오는 구두 소리."),
    (G, "2층 복도에서 녹음한 겁니다. 네, 올라갔어요. 영사실 사진이 필요했거든요."),
], effects=["give:H07"])
topic("g_p_recorder", G, present="H07|T_G1|D5", cond=INV, priority=1, lines=[
    (G, "…알겠어요. 23시 12분, 영사실 문 앞에 있었습니다. 안에서 쿵 소리가 났고, 저는 창고 쪽에 숨었어요."),
    (G, "잠시 뒤 문이 열리고 구두 소리가 계단으로 내려갔어요. 여자 구두. 매표소 그 분이 신는."),
    (G, "그리고 영사기가 다시 돌아가기 시작했어요. 그때는 그냥 교대인 줄 알았죠."),
], effects=["give:T_G2"])

# ---------------- stranger (back row)
topic("s_meet", S, auto=True, lines=[
    (S, "또 만났네요. 이번엔 7열 7번."),
    (S, "상영은 끝나도 필름은 남아요. 당신이 나온 장면도요."),
], effects=["flag:met_stranger", "give:T_S1"])
topic("s_again", S, auto=True, once=False, cond="flag:met_stranger", lines=[(S, "영화는 아직 안 끝났어요.")])
topic("s_who", S, "당신은 누구죠?", "flag:met_stranger", [
    (S, "마지막 방문자가 올 때까지 자리를 지키는 사람이에요. 세 번째니까… 이제 거의 다 왔어요."),
])
topic("s_ticket", S, "제 티켓이 두 장이에요", "flag:met_stranger&has:H02", [
    (S, "1999년에도 당신은 7열 7번이었어요. 기억을 못 할 뿐이죠."),
    (S, "기록을 고치는 사람들 옆에 늘 당신이 있었어요. 호텔에서, 식당에서, 그리고 여기."),
])

# ============================================================ interactions
X = []


def inter(id, prompt, *cases):
    X.append(dict(id=id, prompt=prompt, cases=[dict(cond=c.get("cond", ""), text=c.get("text", ""), doc=c.get("doc", ""),
                                                      sound=c.get("sound", ""), effects=list(c.get("effects", []))) for c in cases]))


inter("i_entrance", "출입문", dict(text="밖은 읍내의 빈 거리. 극장 간판의 전구가 절반쯤 꺼져 있다. 오늘이 마지막 밤이다."))
inter("i_my_ticket", "내 티켓",
      dict(cond=INV + "&!has:H02", text="7열 7번. 발권 22:08. …매표소 폐기함의 티켓과 비교해 보자."),
      dict(text="루멘 시네마 · 3회차 · 7열 7번 · 22:08 발권."))
inter("i_trash_box", "매표소 폐기함",
      dict(cond=INV + "&!has:H02", doc="H02", sound="sfx_page", effects=["give:H02", "give:W4"]),
      dict(cond=INV, doc="H02"),
      dict(text="찢어진 티켓 반쪽들. 매표소 직원이 손님의 반쪽을 모아 두는 곳이다."))
inter("i_schedule", "상영 시간표",
      dict(cond="flag:beat_B04&!has:H04", doc="H04", effects=["give:H04"]),
      dict(cond="flag:beat_B04", doc="H04"),
      dict(text="18:30 〈마지막 열차〉 · 20:40 〈겨울의 손님〉 · 23:30 〈증언 — 1998〉. 마지막 줄의 글씨가 다른 사람 것이다.", effects=["flag:saw_schedule"]))
inter("i_schedule_close", "보드 가까이 보기 (손전등)",
      dict(cond="flag:beat_B04&flag:torch_on&!has:H05", doc="H05", sound="sfx_evidence", effects=["give:H05"]),
      dict(cond="flag:beat_B04&has:H05", doc="H05"),
      dict(cond="flag:beat_B04", text="지운 자국이 있다. 손전등을 켜고 비스듬히 비춰 보면 눌린 선이 보일지도 모른다."),
      dict(text="화이트보드. 마커 냄새."))
inter("i_newspaper", "신문 읽기",
      dict(cond="!has:N01", doc="N01", sound="sfx_page", effects=["give:N01"]),
      dict(doc="N01"))
inter("i_photo", "개관 사진 보기",
      dict(cond="flag:photo_changed&!has:H09", sound="sfx_stinger", doc="H09", effects=["give:H09"]),
      dict(cond="flag:photo_changed", doc="H09"),
      dict(text="1999년 개관 기념 사진. 네 사람. 극장주와 어린 딸, 영사기사 백도현, 그리고 호텔 루멘의 지배인.", effects=["flag:saw_photo"]))
inter("i_concession", "매점", dict(text="셔터가 내려져 있다. '폐관 세일 — 팝콘 1,000원'이라고 쓴 종이가 붙어 있다."))
inter("i_poster", "포스터", dict(text="〈겨울의 손님〉. 1999년 개관작. 포스터 구석에 '7열 7번은 예약석'이라는 낙서."))
inter("i_seat77", "7열 7번에 앉기",
      dict(cond="phase=PreIncident&flag:beat_B04", effects=["screening"]),
      dict(cond="phase=PreIncident", text="아직 2회차가 끝나지 않았다. 로비에서 기다리자."),
      dict(cond="phase=Arrival", text="2회차 상영 중이다. 로비에서 기다리자."),
      dict(text="지금은 앉아 있을 때가 아니다."))
inter("i_screen", "스크린",
      dict(cond=INV, text="정지 프레임이 아직 떠 있다. 영사실 창에 비친 실루엣 — 쓰러진 사람의."),
      dict(text="낡은 스크린. 가운데 작은 구멍이 두 개."))
inter("i_proj_window", "영사실 창",
      dict(cond=INV, text="객석 뒤 위쪽의 작은 창. 영사기의 빛이 아직 새어 나온다."),
      dict(text="영사실 창. 영사기 불빛이 깜빡인다."))
inter("i_proj_door", "영사실 문",
      dict(cond="phase<Investigation", text="잠겨 있다. '관계자 외 출입금지'. 열쇠는 매표소에."),
      dict(text="영사실. 문틀에 긁힌 자국."))
inter("i_body", "피해자",
      dict(cond="!has:H00", doc="H00", effects=["give:H00"]),
      dict(doc="H00"))
inter("i_film_end", "바닥의 필름 조각",
      dict(cond=INV + "&!has:H01", doc="H01", sound="sfx_evidence", effects=["give:H01"]),
      dict(cond=INV, doc="H01"),
      dict(text="필름 조각."))
inter("i_logbook", "영사 일지",
      dict(cond=INV + "&!has:H03", doc="H03", sound="sfx_page", effects=["give:H03"]),
      dict(cond=INV, doc="H03"),
      dict(text="영사 일지. 지금은 볼 수 없다."))
inter("i_reel_shelf", "릴 보관함",
      dict(cond=INV + "&!has:H06", doc="H06", effects=["give:H06"]),
      dict(cond=INV, doc="H06"),
      dict(text="아세테이트 릴 캔이 줄지어 있다."))
inter("i_projector", "영사기",
      dict(cond=INV + "&has:H06", text="루프로 걸린 필름 밑에 다른 필름이 감겨 있다. 백도현의 릴이다."),
      dict(cond=INV, text="영사기가 혼자 돌아간다. 루프 세팅. 누군가 쓰러진 뒤에 걸어 둔 것이다."),
      dict(text="35mm 영사기. 돌아가는 소리가 로비까지 들린다."))
inter("i_safe", "매표소 금고",
      dict(cond=INV + "&!has:H08", doc="H08", sound="sfx_page", effects=["give:H08"]),
      dict(cond=INV, doc="H08"),
      dict(text="작은 금고. 열쇠가 꽂혀 있다. 열려 있다."))
inter("i_intercom", "매표소 인터폰",
      dict(cond=INV, sound="sfx_phone_ring", effects=["deduction"]),
      dict(cond="phase=Ending", text="인터폰 너머로 영사기 소리만 들린다."),
      dict(text="영사실과 연결된 인터폰. 잡음."))
inter("i_restroom", "화장실", dict(text="2층 화장실. 창문으로 비상계단이 보인다."))
inter("i_storage", "창고", dict(cond=INV, text="창고 문 뒤, 숨기 좋은 틈. 바닥에 녹음기 배터리 포장지."), dict(text="청소 도구 창고."))
inter("i_stairs", "계단", dict(text="2층으로 올라가는 계단. 카펫이 닳았다."))
inter("i_newdoor_reels", "릴 캔 선반",
      dict(cond="!has:H10", doc="H10", sound="sfx_whisper", effects=["give:H10"]),
      dict(doc="H10"))
inter("i_last_ticket", "마지막 티켓 확인",
      dict(text="매표기가 뽑아 낸 마지막 티켓. 7열 7번. 상영 기록이 수정되었습니다.", sound="sfx_page", effects=["end"]))

# ============================================================ deductions / hints / verdict
deductions = [
    dict(id="d1", a=["T_O1"], b=["T_G2", "H03", "W3", "T_C2"], result="D1"),
    dict(id="d2", a=["H04"], b=["H05", "W3"], result="D2"),
    dict(id="d3", a=["H01"], b=["H08", "W5"], result="D3"),
    dict(id="d4", a=["H06"], b=["T_C1", "W1"], result="D4"),
    dict(id="d5", a=["T_G1"], b=["H07"], result="D5"),
]
hints = [
    dict(cond="phase=Arrival&!flag:beat_B01", text="매표소의 윤세라에게 티켓을 보여 주자."),
    dict(cond="phase=Arrival", text="2회차가 끝날 때까지 로비를 둘러보자."),
    dict(cond="phase=PreIncident&!flag:beat_B04", text="로비 사람들과 이야기하자. 매표소 근처에서는 보드를 고치는 모습을 볼 수 있다."),
    dict(cond="phase=PreIncident&!has:H04", text="시간표 보드를 확인하자. 손전등을 켜고 가까이서 보면 더 보인다."),
    dict(cond="phase=PreIncident", text="7열 7번에 앉으면 마지막 상영이 시작된다."),
    dict(cond="phase=Incident", text="비명이 들린 2층 영사실로 가자. 문은 윤세라가 연다."),
    dict(cond=INV + "&!has:H00", text="영사실을 조사하자."),
    dict(cond=INV + "&!has:H01", text="영사실 바닥의 필름 조각."),
    dict(cond=INV + "&!has:H03", text="영사실 책상의 영사 일지."),
    dict(cond=INV + "&!has:H07", text="고태성에게 녹음기를 들어보자고 하자."),
    dict(cond=INV + "&has:H07&!has:T_G2", text="녹음기를 고태성에게 '증거 제시'해 보자."),
    dict(cond=INV + "&!has:H02", text="매표소 폐기함을 조사하자."),
    dict(cond=INV + "&!has:H08", text="매표소 금고가 열려 있다."),
    dict(cond=INV + "&!has:T_C1", text="임정옥에게 개관 사진이나 신문을 제시해 보자."),
    dict(cond=INV + "&!has:D1", text="수사 노트에서 윤세라의 진술(T_O1)을 고르고 모순되는 기록과 '연결하기'."),
    dict(cond=INV + "&!has:D3", text="필름 조각과 계약서 사본을 연결해 보자."),
    dict(cond=INV, text="단서가 모였다. 매표소 인터폰으로 최종 추리를 제출하자."),
    dict(cond="phase=Ending", text="매표소로 가자."),
]
verdictChoices = [
    dict(id="culprit", title="백도현을 죽인 사람은 누구인가?", options=[
        dict(id="owner", label="윤세라 — 극장주의 딸"), dict(id="cleaner", label="임정옥 — 청소원"),
        dict(id="critic", label="고태성 — 평론가"), dict(id="stranger", label="이현 — 뒷줄의 관객")]),
    dict(id="motive", title="범행 동기는 무엇인가?", options=[
        dict(id="coverup", label="1998년 대리 서명 위조와 극장 취득의 비밀이 상영되는 것을 막기 위해"),
        dict(id="inherit", label="유산 다툼"),
        dict(id="revenge", label="기사에 대한 보복"),
        dict(id="none", label="동기 없는 우발적 사고")]),
    dict(id="method", title="범행 수법은 무엇인가?", options=[
        dict(id="shove", label="밀어 넘어뜨려 보관함에 부딪히게 한 뒤 방치하고 영사기를 루프로 걸었다"),
        dict(id="blunt", label="둔기로 내리쳤다"),
        dict(id="poison", label="독극물을 먹였다"),
        dict(id="shock", label="영사기 전원으로 감전시켰다")]),
]
answer = dict(culprit="owner", motive="coverup", method="shove",
              keyEvidence=["H03", "H05", "H07", "T_G2", "H01", "D1", "D2", "T_C2"])
coreItems = ["W1", "W2", "W4", "H00", "H01", "H02", "H03", "H04", "H05", "H06", "H07", "H08", "T_O1", "T_C1", "T_G2", "D1", "D3"]
truth = ("백도현은 1998년 호텔 루멘 매매계약서의 '매수인 대리'였다. 열일곱 살 상속인 윤 씨의 이름으로 건물을 사들이기 위해 대리 서명을 해 주었고, 그 돈의 일부로 루멘 시네마가 세워졌다. 폐관일 밤, 그는 30년 동안 찍어 온 자기 고백의 필름 〈증언 — 1998〉을 마지막 회차에 걸려 했다.\n\n"
         "23:05 영사실에서 윤세라는 그를 막으려다 밀쳤고, 백도현은 아세테이트 보관함 모서리에 머리를 부딪혀 쓰러졌다. 윤세라는 그를 두고 영사기를 루프로 걸어 영사실에 사람이 있는 것처럼 꾸몄고, 23:00 교대 서명을 위조했으며, 23:20 보드의 제목을 지웠다.\n\n"
         "그러나 바닥에 남은 20프레임이, 녹음기 속 구두 소리가, 그리고 1999년에 발권된 당신의 티켓이 그것을 기억하고 있었다.")
endings = [
    dict(id="correct", title="진실 복원", text=truth),
    dict(id="partial", title="불완전한 복원",
         text="범인은 맞혔다. 하지만 이야기의 일부가 어긋나 있다.\n\n" + truth + "\n\n<color=#D6AB5C>틀린 항목을 다시 확인하고 추리를 다시 제출할 수 있다.</color>"),
    dict(id="wrong", title="잘못된 기록",
         text="당신의 추리는 기록되었다. 그러나 영사기는 멈추지 않았다.\n\n누군가는 여전히 거짓말을 하고 있다. 마지막 회차의 제목이 '왜' 지워졌는지 다시 생각해 보자.\n\n<color=#D6AB5C>수사를 계속하거나 다시 추리할 수 있다.</color>"),
    dict(id="stranger", title="기록에 없는 사람",
         text="이현은 뒷줄에서 일어나지 않았다.\n\"티켓이 없는 사람은 아무것도 바꿀 수 없어요. …영사기를 다룰 수 있는 사람이라면 몰라도.\"\n\n<color=#D6AB5C>이 사건의 범인은 기록 속에 있다. 다시 추리할 수 있다.</color>"),
    dict(id="collapse", title="기록 붕괴",
         text="세 번의 추리가 모두 기록과 어긋났다.\n필름이 다 감기기 전에 진실을 복원하지 못했다.\n루멘 시네마의 기록은 '그들'의 방식으로 확정되었다.\n\n— 백도현은 23시에 교대하고 퇴근했다. 마지막 회차의 제목은 처음부터 공란이었다."),
]

IMG = {"H00": "thumb3_H00", "H01": "thumb3_H01", "H02": "thumb3_H02", "H03": "thumb3_H03", "H04": "thumb3_H04", "H05": "thumb3_H05",
       "H06": "thumb3_H06", "H07": "thumb3_H07", "H08": "thumb3_H08", "H09": "thumb3_H09", "H10": "thumb3_H10", "N01": "thumb3_N01"}
for it in items:
    if it["id"] in IMG:
        it["image"] = IMG[it["id"]]
    elif it["type"] == "testimony":
        it["image"] = "portrait_ep03_" + it["person"]


def TL(item, person, t, place, kind="fact", t2="", note=""):
    return dict(item=item, person=person, t=t, t2=t2, place=place, kind=kind, note=note)


timeline = [
    TL("", "player", "22:10", "로비 · 도착 · 티켓 7열 7번"),
    TL("W1", "victim", "22:20", "로비 · 윤세라와 언쟁", "witness"),
    TL("W1", "owner", "22:20", "로비 · 백도현과 언쟁", "witness"),
    TL("T_C1", "victim", "22:35", "릴 캔을 들고 영사실로"),
    TL("T_C1", "cleaner", "22:35", "2층 복도 · 목격"),
    TL("", "critic", "22:50", "로비 · 2회차 종료"),
    TL("T_O1", "owner", "23:00", "영사실 교대 (주장)", "claim", "23:05", "본인 진술"),
    TL("T_O1", "victim", "23:00", "퇴근 (윤세라 주장)", "claim", "23:00", "윤세라 진술"),
    TL("H03", "owner", "23:00", "영사 일지 교대 서명 (위조)"),
    TL("H00", "victim", "23:05", "영사실 · 사망 추정 시각"),
    TL("T_G1", "critic", "22:50", "로비·화장실", "claim", "23:30", "본인 진술"),
    TL("T_G2", "critic", "23:12", "2층 복도 · '쿵' 소리와 구두 소리", "fact"),
    TL("H07", "critic", "23:12", "녹음 (2층 복도)"),
    TL("W3", "owner", "23:20", "로비 보드 · 제목 삭제", "witness"),
    TL("T_C2", "cleaner", "23:20", "로비 · 윤세라 목격"),
    TL("W2", "player", "23:30", "7열 7번 · 제목 없는 상영", "fact", "23:48"),
    TL("", "cleaner", "23:50", "영사실 문 앞 · 비명"),
]

data = dict(caseId="ep03", title="마지막 상영", subtitle="루멘 시네마",
            introText="읍내 유일의 극장, 오늘 밤 폐관.\n마지막 회차 티켓이 도착했다.\n\n<size=48>\"상영은 끝나도 필름은 남아요.\"</size>",
            items=items, npcs=npcs, topics=T, interactions=X, deductions=deductions, hints=hints,
            verdictChoices=verdictChoices, answer=answer, coreItems=coreItems, endings=endings, truthText=truth, timeline=timeline)

for it in items:
    for k in ("summary", "detail", "time", "person", "image"):
        it.setdefault(k, "")

# ============================================================ validation (identical to EP.01/02)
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
