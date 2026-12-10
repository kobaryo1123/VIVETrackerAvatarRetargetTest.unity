# 共同開発者向け：VIVE Trackerからアバター追従までの状況

## ① 目指していること

最終目標は、VIVE Pro 2のビデオパススルーを使うMR体験です。鏡の前に立つ鑑賞者の姿勢に追従する身体表象を鏡像に重ね、同期、ずれ、接近、合体、分離、鏡の奥への消失へ展開する演劇的な体験を構築します。

現在の工程は、その土台となる「HTC VIVE Tracker 3.0の姿勢をUnityで受け取り、Humanoidアバターの骨格へ反映する」ことです。実機テストでは腰、左右手首に装着した機器（診断上は左右肩の役割名）、左右足の5点を使っています。

## ② アバターが追従しないと分かってからの検証経過

### 最初に見えていた症状

- Unity Play中、アバターがほとんど動かず、立位でも大きく傾いた／崩れた姿勢に見えると報告されました。更新が滑らかでなく、動かしても反応せず、画面が復帰した後に位置だけ変わるように見える時期もありました。
- その後、HTC Trackerの形をした表示は動くが、アバターは動かないケースが確認されました。SteamVRのVRビューやHMDに見えるTracker形状はSteamVR側の実機表示で、Unityのアバター骨格が動いている証拠ではないことを切り分けました。UnityのPC Game画面にそのSteamVR表示が出ないのも、別の描画経路なので正常です。
- UnityのGame/VRビュー、HMD出力にも黒画面や一時的な灰色画面が発生し、Unity Editor Playと診断ビルドの切り替え、SteamVR再起動のたびに状態が変わることがありました。これはHMD描画・実行アプリの問題として追跡し、アバターの骨格追従とは分けて扱う必要があります。

### モデルと通常アニメーションを分けた確認

- `Biped_Humanoid.fbx` を `Assets/Models/Avatars/` に置き、Humanoid Avatarとして有効であること、Hips・Head・腕・脚の主要ボーンが割り当てられていることを確認しました。モデルの種類やHumanoid Avatarの未設定だけが原因とは考えにくくなりました。
- `Assets/Animations/Diagnostics/` に腕振りのテストクリップとAnimator Controllerを用意し、IKを切って通常アニメーションとメッシュ変形をトラッカー入力から独立に確認する段取りを作りました。このチャットの記録からは、このテストで骨格変形が正常と確定した結果までは確認できません。したがって「通常アニメーション経路は合格」とはまだ扱いません。
- トラッカーの球／ターゲット表示だけが動き、アバターが動かないという観察がありました。これは少なくとも、その再生状態では入力マーカーの移動だけで骨格追従を確認できなかったことを示します。

### トラッカー入力の読み取りを調べた経過

- SteamVRではTrackerが緑点灯し、HMD内ではTracker形状が動く一方、Unity Input Debuggerの `isTracked` が `false`、`devicePosition` が `(0, 0, 0)` になる状態がありました。これはその時のOpenXR Input Action経路から有効なPoseを読めていない証拠で、SteamVR上の緑点灯だけではUnity入力成功とは言えません。
- SteamVRの役割割り当て、OpenXRのPose Control／Action設定、Tracker役割（Camera／Chest等）の組み合わせ、Unity・SteamVRの再起動、OpenXRパッケージ版を調べました。設定を変えた時も、役割名と実際に動かした物理Trackerが対応しているかを個別に確かめる必要がありました。
- 最終的に診断アプリの数値表示を修正し、画面に各行の `INPUT` と `OBJECT` 座標を表示できました。左足を動かすと左足の両方が変化し、その後、腰・右足・左右肩も一つずつ動かして各行の `INPUT` と `OBJECT` が連動することを確認しました。ここで確認できたのは、5点の姿勢入力が診断アプリに届き、対応するUnity Pose Transformまで更新されることです。

## ③ どこまで分かり、何が未解決か

### 確認できたこと

- 5点のTracker入力から診断用Unity Transformまでの経路は実機で確認済みです。最後に確認した診断行は `Waist`、`Left Foot`、`Right Foot`、`Left Shoulder`、`Right Shoulder` でした。
- FBXのHumanoid定義と主要ボーン対応は確認済みです。
- HMD/SteamVR表示でTracker形状が動くことと、UnityのPose Transformが動くこと、アバターの骨格が追従することは、それぞれ別の判定項目です。

### まだ原因を特定できていないこと

- 実機のPose Transformが変わるのに、アバターの腕・脚・胴体が連続的に追従するところは達成できていません。4つのTwo Bone IK制約をシーンに設定しましたが、設定済みであることだけでは、RigBuilderが実行時に評価し、正しい骨を動かした証明になりません。
- 現時点で有力な未検証区間は、Pose TransformからRigBuilder／IK制約を経てHumanoidの骨へ至る部分です。ターゲットの参照先とワールド座標、RootとXR Originのスケール・原点、RigBuilderのLayer、AnimatorとRigの有効状態・評価順、IK Weight／Hintを順にログで確認する必要があります。
- 報告された遅延・停止感の原因も確定していません。ただし、Trackerの表示または診断Transformが動く一方で骨格が止まる状態は、GPU性能だけでは説明できず、まず骨格への接続・評価経路を計測する必要があります。性能が原因でないと断定したわけではありません。
- パススルーMR、鏡の位置合わせ、鏡像からの出現・合体・分離・消失演出は未実装です。

## ④ 現在のシーンと次の検証

`Assets/Diagnostics/HTCTrackerSample/VIVETrackerAvatarRetargetTest.unity` は姿勢リグの検証シーンです。腰でアバターRootを追従させ、左右腕・左右脚にTwo Bone IKを設定しています。元の `VIVETracker` シーンとは分離しています。

次の実機検証では、まず腕一本に絞り、同じフレームで次を記録します。

1. Tracker入力の `isTracked` とPosition。
2. 対応するUnity Pose Transform／IK TargetのワールドPosition。
3. RigBuilder、Animator、Rig Layer、IK Constraintの有効状態とWeight。
4. 対象手首・肘・肩ボーンのワールドPosition。

Tracker入力とIK Targetが動くのに骨Positionが変わらなければRig評価／参照設定を調べます。骨Positionは変わるのに見た目が崩れるなら、Avatar骨対応、Root、スケール、座標系、装着オフセットを調べます。IKを切った腕振りテストも別に再生し、通常アニメーションとIKのどちらで止まるかを判定してから、脚と腰へ広げます。

## GitHub共有時の注意

公開リポジトリに含めた `ProjectSettings/ProjectSettings.asset` では、PS4パスコード値を空にしています。手元の元ファイルは変更していません。現在のGitHubコピーには容量の大きい `Biped_Humanoid.fbx` とTrackerのNormal／Occlusion Mapが未掲載のため、公開コピーだけではアバターテストシーンを完全に再現できません。公開前の自動審査でパスコードの公開が止められ、大容量バイナリの登録も審査入力上限を超えたためです。手元の既存Gitコミットには元の設定値が含まれるので、そのままpushしないでください。

