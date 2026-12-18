# Changelog

## 1.1.0 — 2026-12-18
- 새 기능: **앱별 프로필** — 맨 앞 프로그램에 따라 버튼 배치가 자동으로 바뀜 (버튼 탭에서 만들고, 쓸 프로그램을 적음). 프로필이 있는 앱은 전체 화면이어도 자동 멈춤하지 않음. CLI `controlnow profiles`
- 새 기능: **꾹 누르기 동작** — 버튼마다 꾹 누를 때 할 다른 동작 (누름으로 볼 시간 0.25 ~ 1.5초)
- 새 기능: **정밀 모드** — 'ControlNow › 정밀 모드'를 건 버튼을 누르는 동안 커서가 느려짐 (빠르기 비율은 스틱 · 트리거 탭)
- 새 기능: **배터리 부족 알림** — 무선 컨트롤러 배터리가 '낮음' 이하로 떨어지면 한 번 알림 (설정에서 끌 수 있음)
- 실험실 (기본 꺼짐): 🧪 커서 부드럽게 · 🧪 오른쪽 스틱 튕기기 제스처 · 🧪 누를 때 진동 · 🧪 화면 끝 넘기기
- 고침: 영어 화면에서 버튼 이름 · 연동 안내 등 일부 글이 한국어로 남던 문제, '&' 가 밑줄로 보이던 메뉴 이름

---

- New: **Per-app profiles** — the button layout switches automatically with the program in front (create them in the Buttons tab and list the programs). Apps with a profile don't auto-pause even in full screen. CLI `controlnow profiles`
- New: **Long-press actions** — a second action per button when held (long-press time 0.25–1.5 s)
- New: **Precision mode** — while a button set to 'ControlNow › Precision mode' is held, the cursor slows down (ratio in Sticks and triggers)
- New: **Low battery alert** — notifies once when a wireless controller drops to low battery (can be turned off in Settings)
- Labs (off by default): 🧪 Smooth cursor · 🧪 Right stick flick gestures · 🧪 Vibrate on press · 🧪 Screen edge wrap
- Fixed: some text (button names, integration hints) stayed in Korean in the English UI, and '&' showed as an underline in menu names

## 1.0.2 — 2026-12-18
- 고침: 다른 프로세스(명령 줄 · 관리자로 다시 실행 등)가 바꾼 설정을 켜져 있는 앱이 몰랐고, 나중에 저장하면서 그 값을 덮어쓰던 문제 (설정 파일이 바뀌면 다시 읽고, 저장 직전에도 다시 읽음)

## 1.0.1 — 2026-12-16
- 고침: 창을 열거나 페이지를 바꿀 때 잠깐 검은 화면 · 반쯤 그린 회색 칸으로 깨져 보이던 문제 (다 그린 뒤 한 번에 보이도록)

## 1.0.0 — 2026-12-11
- 첫 출시: Xbox 컨트롤러(XInput, 가이드 버튼 포함)로 PC 조작 — 왼쪽 스틱 마우스(빠르기 · 가속 곡선 · 데드존), 오른쪽 스틱 스크롤(휠 한 칸 단위), 방향키 모드
- 버튼마다 동작: 마우스 버튼 · 키/단축키(꾹 누르면 반복) · 글자 입력 · 매크로 · 미디어/볼륨 · 화면 밝기 · Windows(화상 키보드 · 작업 보기 · 잠금 · 모니터 끄기 …) · 프로그램 실행
- 매크로: key · down · up · text · wait · click · move · wheel 를 한 줄에 하나씩, 저장할 때 틀린 줄 알림
- 연동: ReNow(리플레이 저장 · 최근 30초 · 버퍼 켜기/끄기, 로컬 API) · DeckNow(PIN 으로 연결해 덱 버튼 누르기)
- 가이드 버튼이나 Back + Start 1초로 켜기 · 끄기(진동), 전체 화면 게임이 앞에 있으면 자동 멈춤
- 알림 영역 · 로그인할 때 시작, CLI(status · bindings · bind · run · macros), 심플 다크 / 라이트(자동), 한국어 / English, 자체 자동 업데이트, 버그 리포트 · 문의 · 후원
