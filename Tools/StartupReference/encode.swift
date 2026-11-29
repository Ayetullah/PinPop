import Foundation
import AVFoundation
import AppKit
let source=CommandLine.arguments[1],destination=CommandLine.arguments[2]
let url=URL(fileURLWithPath:destination)
if FileManager.default.fileExists(atPath:destination){try FileManager.default.removeItem(at:url)}
let writer=try AVAssetWriter(outputURL:url,fileType:.mp4)
let input=AVAssetWriterInput(mediaType:.video,outputSettings:[AVVideoCodecKey:AVVideoCodecType.h264,AVVideoWidthKey:830,AVVideoHeightKey:1896,AVVideoCompressionPropertiesKey:[AVVideoAverageBitRateKey:6000000,AVVideoProfileLevelKey:AVVideoProfileLevelH264HighAutoLevel,AVVideoMaxKeyFrameIntervalKey:60]])
input.expectsMediaDataInRealTime=false
let adapter=AVAssetWriterInputPixelBufferAdaptor(assetWriterInput:input,sourcePixelBufferAttributes:[kCVPixelBufferPixelFormatTypeKey as String:kCVPixelFormatType_32ARGB,kCVPixelBufferWidthKey as String:830,kCVPixelBufferHeightKey as String:1896,kCVPixelBufferCGImageCompatibilityKey as String:true,kCVPixelBufferCGBitmapContextCompatibilityKey as String:true])
writer.add(input);writer.startWriting();writer.startSession(atSourceTime:.zero)
for index in 0..<214 {
 while !input.isReadyForMoreMediaData {Thread.sleep(forTimeInterval:0.002)}
 try autoreleasepool {
  let file=URL(fileURLWithPath:source).appendingPathComponent(String(format:"%04d.png",index))
  guard let image=NSImage(contentsOf:file),let cg=image.cgImage(forProposedRect:nil,context:nil,hints:nil) else{throw NSError(domain:"Missing frame",code:index)}
  var buffer:CVPixelBuffer?;CVPixelBufferPoolCreatePixelBuffer(kCFAllocatorDefault,adapter.pixelBufferPool!,&buffer)
  let pixel=buffer!;CVPixelBufferLockBaseAddress(pixel,[])
  let context=CGContext(data:CVPixelBufferGetBaseAddress(pixel),width:830,height:1896,bitsPerComponent:8,bytesPerRow:CVPixelBufferGetBytesPerRow(pixel),space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.noneSkipFirst.rawValue)!
  context.draw(cg,in:CGRect(x:0,y:0,width:830,height:1896));CVPixelBufferUnlockBaseAddress(pixel,[])
  guard adapter.append(pixel,withPresentationTime:CMTime(value:Int64(index),timescale:60)) else{throw writer.error ?? NSError(domain:"Encode frame",code:index)}
 }
}
input.markAsFinished();let done=DispatchSemaphore(value:0);writer.finishWriting{done.signal()};done.wait()
if let error=writer.error {throw error}
print("Encoded H.264:",destination)
