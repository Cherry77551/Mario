# Mario
学习 unity的第一个demo

Unity 角色物理
- transform.Translate 绕过物理引擎：它不会更新 Rigidbody2D 的内部位置；和 rb.MovePosition 混用时，位置会不同步，rb.Raycast 的落地判断与碰撞也会不稳定；如果它替换掉了应用 velocity.y 的代码，跳跃会直接没有位移。
- 自动前进容易让角色离开地面：isGrounded 为 false 时不会进入 GroundedMovement，自然无法起跳；测试跳跃时不要用恒定速度强迫角色移动。
- 组件查找范围：GetComponent 只查找当前物体，子物体上的组件要用 GetComponentInParent；之前 PlayerSprites 的 NullReferenceException 就来自这个原因。
- Play 模式热重载警告：出现 referenced script is missing 时，先退出 Play 再进入；这通常是编译期间脚本被热重载导致的临时状态。
- 构建场景顺序决定 APK 的启动页：Build Settings 里第一个启用的场景就是 App 打开后的页面；Editor 里 Play 哪个场景不受它限制。

Android 构建
- 架构不匹配：super 默认构建 ARMv7，但手机是 ARM64；Unity 2022 下 ARM64 需要 IL2CPP。报错提示里已经写明这一点。
- 包名不能包含 Java 关键字：com.DefaultCompany.super 中的 super 是 Java 关键字，所以 AAPT 资源链接会失败；需要显式设置合法包名，例如 com.defaultcompany.mariophone。
- 输入系统不能混用：super 使用旧版 Input Manager；Pointer.current、Accelerometer.current 属于新 Input System。旧版的 Input.acceleration、Input.touchCount 可以直接使用。
- 单位要确认：旧版 Input.acceleration 和新版加速度计在 Android 上读到的都是 g 值（约 1g=9.8m/s²），所以阈值 1.5 实际表示 1.5g。
- 设备旋转会让点击坐标失效：旧 App 实际按横屏 2400×1080 运行，使用竖屏坐标点击按钮就不会命中；IMGUI 的坐标原点与触摸坐标的原点也相反。
