# NPC 대화 초상화를 로컬 AI 그림으로 (2026-11-29)

사람 결정(2026-11-29): 대화 초상화를 로컬 AI 그림으로 바꾼다. 처음 고른 화풍(Z-Image + 도트 LoRA 0.8, `Docs/NpcArtDrafts.md`)을 Anima와 비교한 뒤 **Anima aesthetic v1.1**로 정했다. `PortraitArt.People` 21명 × 표정 여섯(`Expression`).

## 게임 안

- 그림: `Assets/_Project/Resources/Portraits/<id>_<표정>.png`(표정은 `neutral` `happy` `surprised` `angry` `sad` `thinking`). 크기는 지금 초상화 판(42×52)의 6배인 252×312, 배경은 투명. PC 대화 상자(판 한 칸이 3점)를 점 하나에 2픽셀인 화면에서 픽셀 그대로 보인다
- 코드: `PortraitPictures.Of(id, 표정)`이 읽고, `UiSkin.Portrait(slot, id, look, 색, 표정, …)`이 그림이 있으면 그 그림을, 없으면 지금 `PortraitArt` 그림을 그린다. 자리와 크기는 코드 그림과 같다(`UiSkin.PortraitSize`, 휴대폰 가로는 위 36줄만). 한 표정만 빠지면 그 사람의 `neutral`을 쓴다
- 쓰는 곳: 대화 상자(`StoryScreen`), 가방의 이웃 목록(`InventoryWindow.Encounters`), 일지(`InventoryWindow.Journal`)
- 시험: PlayMode `PortraitPictureTests`(21명 × 여섯이 다 있고 크기가 맞는지, 없는 사람은 코드 그림)

## 만드는 순서

도구는 `DevTools/ArtImport/LocalAi/`, 프롬프트는 `drafts_2026-11-29/`. `F:\Comfy-Desktop\gpu-lock.json`을 잡고 헤드리스 ComfyUI(이번엔 포트 8195)를 켠다(`Docs/ArtSources.md` 로컬 AI로 보스 그림).

1. 정면: `MODEL=anima-aesthetic-v1.1.safetensors python -I comfy.py anima an_aesthetic_<id> drafts_2026-11-29/p_<id>.txt 1 2`(1024², er_sde 30스텝 CFG 4.5, 장당 약 8초. 사람의 배치 UI "2D 이미지 (Anima)"와 같은 설정). 사람이 시드를 고른다
2. 표정: `python -I comfy.py edit <neutral.png> an_faces/<id>_<표정> 5 "$(cat e_<표정>.txt) $(cat k_<id>.txt)"`(Qwen-Image-Edit 2511 + Lightning 4단계, 장당 약 40초). `k_<id>.txt`는 그 사람 얼굴에서 지킬 것(홍조·주근깨·흉터·수염)과, 노인이 아니면 "매끈한 젊은 피부". 분노는 잔잔하게(입을 다물고 차분히 노려보기)
3. 주름 손보기: `python -I unline.py --list unline.json <얼굴 폴더>` — 사람이 고른 그림마다 상자를 적어 둔 대로(1024 그림 좌표) 웃을 때 입가 주름, 팔자주름, 눈 밑 음영·선을 지운다. 상자 종류: 그냥(상자 안의 어두운 선을 모두), `small`(피부 위에 따로 놓인 작은 획만: 눈·코·입 선과 눈동자는 남는다), `eye`(`small` + 눈 밑의 옅은 음영을 그 피부색으로)
4. 게임 크기: `python -I portrait.py <얼굴 폴더> <out> <id> ...` — 둘레에서 이어진 평평한 배경을 지우고, 표정 그림은 바뀐 곳 중 머리까지 닿은 것만 남기고 나머지는 `neutral`에서 가져온다(편집이 손을 더하거나 옮기는 일이 있어서. 몸은 여섯 표정이 같다), 모두 `neutral`의 같은 상자(1024 그림에서 높이 960, 머리 가운데, 머리 위에 맞춤)로 잘라 252×312로 줄인다
5. `out/*.png`를 `Resources/Portraits/`에 복사한다

## 해 보고 안 것

- 표정 편집은 몸을 바꾸기도 한다(손을 모으기, 턱에 손). 바뀐 곳 중 머리에 닿은 것만 쓰니 몸은 그대로다. 생각 표정의 턱에 댄 손은 남는다
- 편집 모델(CFG 1)에 "주름을 만들지 말라"고 쓰면 오히려 생긴다. 바라는 것만 쓴다. 편집으로 주름만 지우게 하면 입까지 지워져서(용사) 픽셀로 지운다
- 눈 밑 음영을 넓은 상자로 지우면 볼의 명암까지 납작해지고, 가장자리에서 채우면 눈 선의 어두운 색이 번진다. 그래서 상자는 눈 바로 밑으로 좁게, 음영은 그 피부색으로 칠한다. 어두운 피부가 명암으로 이어진 얼굴(마족 파수꾼)과 얼굴 전체가 거친 명암인 얼굴(항구지기)은 지우면 얼룩이 져서 손대지 않거나 조금만 지웠다
- 고른 상인 그림은 두건 그림자에 얼굴이 가려 표정은 입 모양만 바뀐다

## 고른 것 (사람, 2026-11-29)

- 화풍: Anima aesthetic, 시드 1(비교한 여덟: 촌장·미나·대장장이·상인·여왕·용사·마족 장로·떠돌이 상인)
- 나머지 열셋도 시드 1, 다만 근위대장·어부 하루·광부 브렌은 시드 2(1은 눈이 가려지거나 감겼다)
- 노인(촌장·마족 장로·광부 반장·신전지기·광석상)은 주름을 둔다
