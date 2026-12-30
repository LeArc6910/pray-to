# 원거리 새 직업 문서 (2026-12-29 시작)

`Docs/RangedExpansion.md`의 2·3단계에서 더하는 직업의 스킬 문서다. 틀(12칸, 필살기 칸, 갈림길 5단계, 결정 허용, 필살기 단계)은 `Docs/ClassW1/README.md`, 고유 장치 바이트는 `Docs/ClassW0.md`를 따른다. 네 직업 모두 `classes.csv`의 무기가 `ranged`라 활·석궁·총·대포를 다 쓴다(`Docs/Weapons.md` "총과 대포").

| 직업 | 문서 | 역할 | 고유 장치(화면) | 상태 |
|---|---|---|---|---|
| 총사 | [gunner.md](gunner.md) | 공격(제자리 화력) | 조준 0~5(강철빛 점 다섯) | 됨(0.198.0) |
| 사냥꾼 | [hunter.md](hunter.md) | 제어(덫) | 덫 주머니 0~5(호박빛 점 다섯) | 됨(0.198.0) |
| 아틸러리 | [artillery.md](artillery.md) | 공격(포탑) | 탄약 0~10(놋쇠빛 점 열) | 됨(0.200.0) |
| 연금술사 | [alchemist.md](alchemist.md) | 지원(장판) | 조합 0~5(청록빛 점 다섯) | 됨(0.200.0) |

궁수의 스킬 둘도 같은 버전에서 바꿨다(`Docs/ClassW1/ranger.md`): `덫` → **추적 화살**, `저격 자세` → **달리며 쏘기**. 궁수는 표식과 기동, 총사는 제자리 화력, 사냥꾼은 덫이다. 옛 저장본에서 `덫`·`저격 자세`를 배운 캐릭터는 불러올 때 같은 단계·갈림길 자리·칸 그대로 새 스킬로 옮겨진다(`CharacterSave`).

## 원거리 직업 다섯이 다른 점

| | 궁수 | 총사 | 사냥꾼 | 아틸러리 | 연금술사 |
|---|---|---|---|---|---|
| 잘하는 자리 | 움직이며 쏘기 | 한자리에 서서 쏘기 | 적이 올 길을 먼저 막기 | 포탑을 세운 자리로 끌어들이기 | 팀이 설 자리를 만들기 |
| 쌓는 것 | 적에게 표식 | 나에게 조준 | 주머니에 덫 | 포탑에 탄약 | 겹친 장판(조합) |
| 동료에게 주는 것 | 표식된 적이 더 아프게 맞음 | 엄폐물(막기, 받는 피해 -15%), 섬광탄 | 걸린 적이 더 아프게 맞음, 몬스터 묶기 | 방호막(받는 피해 -25%), 방어도 깎기 | 회복, 피해·속도·방어 강화, 상태 이상 지우기 |
| 약한 때 | 표식이 흩어질 때 | 자주 움직여야 할 때 | 덫이 바닥났을 때 | 싸움터가 자주 바뀔 때 | 팀이 흩어질 때, 혼자일 때 |

## 그림과 이펙트의 출처

임시로 빌려 쓰는 것은 없다. 아이콘 `Art/SkillArt.W3.cs`·`SkillArt.Artillery.cs`·`SkillArt.Alchemist.cs`, 소리 `Art/SoundArt.W3.cs`·`SoundArt.Artillery.cs`·`SoundArt.Alchemist.cs`, 설치물(엄폐물·화약통·덫·울타리·미끼·사냥터) `Art/TrapArt.cs`와 `WorldView.Shown.Hunt.cs`, 포탑·보급 상자·방호막·포탄 `Art/TurretArt.cs`와 `WorldView.Shown.Artillery.cs`, 병과 장판 `Art/FlaskArt.cs`와 `WorldView.Shown.Alchemist.cs`, 시전 동작 `Art/HeroArt.Skills.<직업>.cs`, 이펙트 `Art/SkillFx.New.<직업>.cs`(필살기 `.Grand.cs`), 이펙트 조각 `Art/SkillFxArt.New.<직업>.cs`. 기준은 `Docs/PlayerMotion.md`.
