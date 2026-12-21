import XCTest
final class FieldChecks:XCTestCase {
    @MainActor
    func testTouchMatch() {
        continueAfterFailure = false
        let game=XCUIApplication(bundleIdentifier:"io.github.nearbycoder.turfquake")
        game.launch()
        XCTAssertTrue(game.wait(for:.runningForeground,timeout:10))
        XCUIDevice.shared.orientation = .landscapeLeft
        Thread.sleep(forTimeInterval:1.5)
        let bounds=game.frame
        print("Field size",bounds)
        XCTAssertGreaterThan(bounds.width,bounds.height)
        let factor=min(bounds.width/1600,bounds.height/900)
        func hit(_ x:CGFloat,_ y:CGFloat) {
            game.coordinate(withNormalizedOffset:CGVector(dx:0.5,dy:0.5)).withOffset(CGVector(dx:(x-800)*factor,dy:(y-450)*factor)).tap()
        }
        func capture(_ name:String) {
            Thread.sleep(forTimeInterval:0.4)
            XCTAssertEqual(game.state,.runningForeground)
            let frame=XCTAttachment(screenshot:XCUIScreen.main.screenshot())
            frame.name=name
            frame.lifetime = .keepAlways
            add(frame)
        }
        capture("Title")
        hit(317,574)
        capture("Clubs")
        hit(830,815)
        capture("Playbook")
        hit(231,392)
        Thread.sleep(forTimeInterval:0.7)
        capture("Set")
        let right=800+bounds.width/factor/2-114
        hit(right-157,683)
        hit(right-267,435)
        capture("Throw")
        Thread.sleep(forTimeInterval:1.5)
        capture("Aftershock")
        hit(right-55,51)
        capture("Pause")
        hit(274,594)
        capture("Replay")
        hit(610,775)
        hit(1020,775)
        capture("SecondAngle")
    }
}
